using expenseTracker.Shared.DTOs.Common;
using Newtonsoft.Json;
using System.Net;

namespace expenseTracker.Gateway.Middleware
{
    public class ErrorHandlingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ErrorHandlingMiddleware> _logger;

        public ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception occurred");
                await HandleExceptionAsync(context, ex);
            }
        }

        private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            context.Response.ContentType = "application/json";

            var response = exception switch
            {
                ArgumentException => new
                {
                    StatusCode = (int)HttpStatusCode.BadRequest,
                    Response = ServiceResponseDto<object>.ErrorResult("Invalid request parameters", exception.Message)
                },
                UnauthorizedAccessException => new
                {
                    StatusCode = (int)HttpStatusCode.Unauthorized,
                    Response = ServiceResponseDto<object>.ErrorResult("Unauthorized access", exception.Message)
                },
                TimeoutException => new
                {
                    StatusCode = (int)HttpStatusCode.RequestTimeout,
                    Response = ServiceResponseDto<object>.ErrorResult("Request timeout", "The request took too long to process")
                },
                _ => new
                {
                    StatusCode = (int)HttpStatusCode.InternalServerError,
                    Response = ServiceResponseDto<object>.ErrorResult("Internal server error", "An unexpected error occurred")
                }
            };

            context.Response.StatusCode = response.StatusCode;
            await context.Response.WriteAsync(JsonConvert.SerializeObject(response.Response));
        }
    }
}
