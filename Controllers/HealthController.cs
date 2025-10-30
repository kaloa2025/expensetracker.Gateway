using expenseTracker.Gateway.Configuration;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace expenseTracker.Gateway.Controllers
{
    [Route("health")]
    [ApiController]
    public class HealthController : ControllerBase
    {
        private readonly ILogger<HealthController> _logger;
        private readonly ServiceConfiguration _serviceConfig;
        private readonly HttpClient _httpClient;

        public HealthController(
            ILogger<HealthController> logger,
            IOptions<ServiceConfiguration> serviceConfig,
            HttpClient httpClient)
        {
            _logger = logger;
            _serviceConfig = serviceConfig.Value;
            _httpClient = httpClient;
        }

        /// <summary>
        /// Basic health check endpoint
        /// </summary>
        [HttpGet]
        public IActionResult GetHealth()
        {
            _logger.LogDebug("Health check requested");

            return Ok(new
            {
                Status = "Healthy",
                Timestamp = DateTime.UtcNow,
                Service = "ExpenseTracker.Gateway",
                Version = "1.0.0"
            });
        }

        /// <summary>
        /// Readiness probe - checks if gateway is ready to handle requests
        /// </summary>
        [HttpGet("ready")]
        public IActionResult GetReadiness()
        {
            try
            {
                // Perform readiness checks
                var checks = new Dictionary<string, object>
                {
                    ["timestamp"] = DateTime.UtcNow,
                    ["status"] = "Ready"
                };

                _logger.LogDebug("Readiness check passed");

                return Ok(new
                {
                    Status = "Ready",
                    Checks = checks,
                    Service = "ExpenseTracker.Gateway"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Readiness check failed");
                return StatusCode(503, new
                {
                    Status = "Not Ready",
                    Error = ex.Message,
                    Service = "ExpenseTracker.Gateway"
                });
            }
        }

        /// <summary>
        /// Liveness probe - checks if gateway is alive
        /// </summary>
        [HttpGet("live")]
        public async Task<IActionResult> GetLiveness()
        {
            try
            {
                var checks = new Dictionary<string, object>();

                // Check downstream services
                var coreServiceStatus = await CheckServiceHealth(_serviceConfig.CoreService.BaseUrl);
                checks["coreService"] = coreServiceStatus;

                var overallStatus = coreServiceStatus.Status == "Healthy" ? "Healthy" : "Degraded";

                _logger.LogDebug("Liveness check completed with status: {Status}", overallStatus);

                return Ok(new
                {
                    Status = overallStatus,
                    Timestamp = DateTime.UtcNow,
                    Checks = checks,
                    Service = "ExpenseTracker.Gateway"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Liveness check failed");
                return StatusCode(503, new
                {
                    Status = "Unhealthy",
                    Error = ex.Message,
                    Timestamp = DateTime.UtcNow,
                    Service = "ExpenseTracker.Gateway"
                });
            }
        }

        private async Task<dynamic> CheckServiceHealth(string serviceUrl)
        {
            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                var response = await _httpClient.GetAsync($"{serviceUrl}/health", cts.Token);

                return new
                {
                    Status = response.IsSuccessStatusCode ? "Healthy" : "Unhealthy",
                    Url = serviceUrl,
                    ResponseTime = DateTimeOffset.UtcNow
                };
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Health check failed for service: {ServiceUrl}", serviceUrl);
                return new
                {
                    Status = "Unhealthy",
                    Url = serviceUrl,
                    Error = ex.Message,
                    ResponseTime = DateTimeOffset.UtcNow
                };
            }
        }
    }
}
