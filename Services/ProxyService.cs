using expenseTracker.Gateway.Configuration;
using expenseTracker.Gateway.Services.Interfaces;
using expenseTracker.Shared.DTOs.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using System.Text;

namespace expenseTracker.Gateway.Services
{
    public class ProxyService : IProxyService
    {
        private readonly HttpClient _httpClient;
        private readonly ServiceConfiguration _serviceConfig;
        private readonly ILogger<ProxyService> _logger;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public ProxyService(
            HttpClient httpClient,
            IOptions<ServiceConfiguration> serviceConfig,
            ILogger<ProxyService> logger,
            IHttpContextAccessor httpContextAccessor)
        {
            _httpClient = httpClient;
            _serviceConfig = serviceConfig.Value;
            _logger = logger;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<IActionResult> ForwardAsync(string serviceName, string path, object? body = null, HttpMethod? method = null)
        {
            method ??= HttpMethod.Post;

            try
            {
                var baseUrl = GetServiceBaseUrl(serviceName);
                var requestUri = $"{baseUrl.TrimEnd('/')}{path}";

                var request = new HttpRequestMessage(method, requestUri);

                // Copy headers from original request (excluding certain headers)
                CopyHeaders(request);

                // Add body if provided
                if (body != null && (method == HttpMethod.Post || method == HttpMethod.Put))
                {
                    var jsonBody = JsonConvert.SerializeObject(body);
                    request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
                }

                _logger.LogInformation("Forwarding {Method} request to {Uri}", method, requestUri);

                var response = await _httpClient.SendAsync(request);
                var responseContent = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("Received response from {Uri} with status {StatusCode}", requestUri, response.StatusCode);

                return new ContentResult
                {
                    StatusCode = (int)response.StatusCode,
                    Content = responseContent,
                    ContentType = "application/json"
                };
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "HTTP request failed for service {ServiceName} at path {Path}", serviceName, path);
                return CreateErrorResponse("Service unavailable. Please try again later.", 503);
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogError(ex, "Request timeout for service {ServiceName} at path {Path}", serviceName, path);
                return CreateErrorResponse("Request timeout. Please try again.", 408);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error forwarding request to service {ServiceName} at path {Path}", serviceName, path);
                return CreateErrorResponse("An unexpected error occurred.", 500);
            }
        }

        public async Task<IActionResult> ForwardGetAsync(string serviceName, string path, object? queryParams = null)
        {
            if (queryParams != null)
            {
                var queryString = BuildQueryString(queryParams);
                path = $"{path}?{queryString}";
            }

            return await ForwardAsync(serviceName, path, null, HttpMethod.Get);
        }

        public async Task<IActionResult> ForwardPostAsync(string serviceName, string path, object body)
        {
            return await ForwardAsync(serviceName, path, body, HttpMethod.Post);
        }

        public async Task<IActionResult> ForwardPutAsync(string serviceName, string path, object body)
        {
            return await ForwardAsync(serviceName, path, body, HttpMethod.Put);
        }

        public async Task<IActionResult> ForwardDeleteAsync(string serviceName, string path)
        {
            return await ForwardAsync(serviceName, path, null, HttpMethod.Delete);
        }

        private string GetServiceBaseUrl(string serviceName)
        {
            return serviceName.ToLower() switch
            {
                "authservice" => _serviceConfig.CoreService.BaseUrl,
                _ => throw new ArgumentException($"Unknown service: {serviceName}")
            };
        }

        private void CopyHeaders(HttpRequestMessage request)
        {
            var context = _httpContextAccessor.HttpContext;
            if (context == null) return;

            var headersToSkip = new HashSet<string>
        {
            "host", "content-length", "connection", "accept-encoding"
        };

            foreach (var header in context.Request.Headers)
            {
                if (!headersToSkip.Contains(header.Key.ToLower()))
                {
                    try
                    {
                        request.Headers.TryAddWithoutValidation(header.Key, header.Value.AsEnumerable());
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to copy header {HeaderKey}", header.Key);
                    }
                }
            }
        }

        private static string BuildQueryString(object queryParams)
        {
            var properties = queryParams.GetType().GetProperties()
                .Where(p => p.GetValue(queryParams) != null)
                .Select(p => $"{p.Name}={Uri.EscapeDataString(p.GetValue(queryParams)?.ToString() ?? "")}");

            return string.Join("&", properties);
        }

        private static ContentResult CreateErrorResponse(string message, int statusCode)
        {
            var errorResponse = ServiceResponseDto<object>.ErrorResult(message);
            return new ContentResult
            {
                StatusCode = statusCode,
                Content = JsonConvert.SerializeObject(errorResponse),
                ContentType = "application/json"
            };
        }
    }
}
