using expenseTracker.Gateway.Services.Interfaces;
using expenseTracker.Shared.DTOs.Common;
using Newtonsoft.Json;

namespace expenseTracker.Gateway.Middleware
{
    public class JwtValidationMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<JwtValidationMiddleware> _logger;

        public JwtValidationMiddleware(RequestDelegate next, ILogger<JwtValidationMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context, ITokenValidationService tokenService)
        {
            // Skip validation for certain paths
            if (ShouldSkipValidation(context.Request.Path))
            {
                await _next(context);
                return;
            }

            var token = ExtractToken(context.Request);

            if (!string.IsNullOrEmpty(token))
            {
                var principal = await tokenService.ValidateTokenAsync(token);
                if (principal != null)
                {
                    context.User = principal;
                    context.Items["UserId"] = tokenService.GetUserIdFromToken(token);
                    context.Items["UserEmail"] = tokenService.GetEmailFromToken(token);

                    _logger.LogDebug("JWT validation successful for user {UserId}", context.Items["UserId"]);
                }
                else
                {
                    _logger.LogWarning("JWT validation failed for token");

                    // For protected routes, return 401
                    if (RequiresAuthentication(context.Request.Path))
                    {
                        await WriteUnauthorizedResponse(context);
                        return;
                    }
                }
            }
            else if (RequiresAuthentication(context.Request.Path))
            {
                _logger.LogWarning("No token provided for protected route {Path}", context.Request.Path);
                await WriteUnauthorizedResponse(context);
                return;
            }

            await _next(context);
        }

        private static string? ExtractToken(HttpRequest request)
        {
            var authorization = request.Headers.Authorization.FirstOrDefault();

            if (string.IsNullOrEmpty(authorization))
                return null;

            if (authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                return authorization.Substring("Bearer ".Length).Trim();

            return null;
        }

        private static bool ShouldSkipValidation(string path)
        {
            var publicPaths = new[]
            {
            "/health",
            "/api/auth/login",
            "/api/auth/register",
            "/api/auth/forgot-password",
            "/api/auth/reset-password",
            "/api/auth/verify-otp",
            "/api/auth/resend-otp",
            "/swagger"
        };

            return publicPaths.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase));
        }

        private static bool RequiresAuthentication(string path)
        {
            var protectedPaths = new[]
            {
            "/api/auth/change-password",
            "/api/auth/logout",
            "/api/auth/profile"
        };

            return protectedPaths.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase));
        }

        private static async Task WriteUnauthorizedResponse(HttpContext context)
        {
            context.Response.StatusCode = 401;
            context.Response.ContentType = "application/json";

            var response = ServiceResponseDto<object>.ErrorResult("Authentication required");
            var json = JsonConvert.SerializeObject(response);

            await context.Response.WriteAsync(json);

        }
    }
}