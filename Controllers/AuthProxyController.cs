using expenseTracker.Gateway.Services.Interfaces;
using expenseTracker.Shared.DTOs.Auth;
using expenseTracker.Shared.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace expenseTracker.Gateway.Controllers
{
    [Route("api/auth")]
    [ApiController]
    public class AuthProxyController : ControllerBase
    {
        private readonly IProxyService _proxyService;
        private readonly ILogger<AuthProxyController> _logger;

        public AuthProxyController(IProxyService proxyService, ILogger<AuthProxyController> logger)
        {
            _proxyService = proxyService;
            _logger = logger;
        }

        /// <summary>
        /// User login endpoint
        /// </summary>
        [HttpPost("login")]
        [ProducesResponseType(typeof(AuthResponseDto), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
        {
            _logger.LogInformation("Login request received for email: {Email}", request.Email);

            if (!ModelState.IsValid)
            {
                _logger.LogWarning("Invalid login request for email: {Email}", request.Email);
                return BadRequest(ModelState);
            }

            return await _proxyService.ForwardPostAsync("CoreService", ServiceEndpoints.Auth.Login, request);
        }

        /// <summary>
        /// User registration endpoint
        /// </summary>
        [HttpPost("register")]
        [ProducesResponseType(typeof(AuthResponseDto), 201)]
        [ProducesResponseType(400)]
        [ProducesResponseType(409)]
        public async Task<IActionResult> Register([FromBody] RegisterRequestDto request)
        {
            _logger.LogInformation("Registration request received for email: {Email}", request.Email);

            if (!ModelState.IsValid)
            {
                _logger.LogWarning("Invalid registration request for email: {Email}", request.Email);
                return BadRequest(ModelState);
            }

            return await _proxyService.ForwardPostAsync("CoreService", ServiceEndpoints.Auth.Register, request);
        }

        /// <summary>
        /// Refresh access token endpoint
        /// </summary>
        [HttpPost("refresh")]
        [ProducesResponseType(typeof(AuthResponseDto), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequestDto request)
        {
            _logger.LogInformation("Token refresh request received");

            if (!ModelState.IsValid)
            {
                _logger.LogWarning("Invalid refresh token request");
                return BadRequest(ModelState);
            }

            return await _proxyService.ForwardPostAsync("CoreService", ServiceEndpoints.Auth.RefreshToken, request);
        }

        /// <summary>
        /// User logout endpoint
        /// </summary>
        [HttpPost("logout")]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> Logout([FromBody] RefreshTokenRequestDto request)
        {
            var userId = HttpContext.Items["UserId"]?.ToString();
            _logger.LogInformation("Logout request received for user: {UserId}", userId);

            if (!ModelState.IsValid)
            {
                _logger.LogWarning("Invalid logout request for user: {UserId}", userId);
                return BadRequest(ModelState);
            }

            return await _proxyService.ForwardPostAsync("CoreService", ServiceEndpoints.Auth.Logout, request);
        }

        /// <summary>
        /// Forgot password endpoint
        /// </summary>
        [HttpPost("forgot-password")]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequestDto request)
        {
            _logger.LogInformation("Forgot password request received for email: {Email}", request.Email);

            if (!ModelState.IsValid)
            {
                _logger.LogWarning("Invalid forgot password request for email: {Email}", request.Email);
                return BadRequest(ModelState);
            }

            return await _proxyService.ForwardPostAsync("CoreService", ServiceEndpoints.Auth.ForgotPassword, request);
        }

        /// <summary>
        /// Verify OTP endpoint
        /// </summary>
        [HttpPost("verify-otp")]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpRequestDto request)
        {
            _logger.LogInformation("OTP verification request received for email: {Email}", request.Email);

            if (!ModelState.IsValid)
            {
                _logger.LogWarning("Invalid OTP verification request for email: {Email}", request.Email);
                return BadRequest(ModelState);
            }

            return await _proxyService.ForwardPostAsync("CoreService", ServiceEndpoints.Auth.VerifyOtp, request);
        }

        /// <summary>
        /// Reset password endpoint
        /// </summary>
        [HttpPost("reset-password")]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequestDto request)
        {
            _logger.LogInformation("Password reset request received for email: {Email}", request.Email);

            if (!ModelState.IsValid)
            {
                _logger.LogWarning("Invalid password reset request for email: {Email}", request.Email);
                return BadRequest(ModelState);
            }

            return await _proxyService.ForwardPostAsync("CoreService", ServiceEndpoints.Auth.ResetPassword, request);
        }

        /// <summary>
        /// Change password endpoint (requires authentication)
        /// </summary>
        [HttpPost("change-password")]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequestDto request)
        {
            var userId = HttpContext.Items["UserId"]?.ToString();
            _logger.LogInformation("Change password request received for user: {UserId}", userId);

            if (!ModelState.IsValid)
            {
                _logger.LogWarning("Invalid change password request for user: {UserId}", userId);
                return BadRequest(ModelState);
            }

            // Add user ID to the request for the auth service
            var requestWithUserId = new
            {
                UserId = userId,
                request.CurrentPassword,
                request.NewPassword,
                request.ConfirmPassword
            };

            return await _proxyService.ForwardPostAsync("CoreService", ServiceEndpoints.Auth.ChangePassword, requestWithUserId);
        }

        /// <summary>
        /// Resend OTP endpoint
        /// </summary>
        [HttpPost("resend-otp")]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(429)] // Too Many Requests
        public async Task<IActionResult> ResendOtp([FromBody] ResendOtpRequestDto request)
        {
            _logger.LogInformation("Resend OTP request received for email: {Email}", request.Email);

            if (!ModelState.IsValid)
            {
                _logger.LogWarning("Invalid resend OTP request for email: {Email}", request.Email);
                return BadRequest(ModelState);
            }

            return await _proxyService.ForwardPostAsync("CoreService", ServiceEndpoints.Auth.ResendOtp, request);
        }

        /// <summary>
        /// Get user profile endpoint (requires authentication)
        /// </summary>
        [HttpGet("profile")]
        [ProducesResponseType(typeof(UserDto), 200)]
        [ProducesResponseType(401)]
        public async Task<IActionResult> GetProfile()
        {
            var userId = HttpContext.Items["UserId"]?.ToString();
            _logger.LogInformation("Get profile request received for user: {UserId}", userId);

            if (string.IsNullOrEmpty(userId))
            {
                _logger.LogWarning("Get profile request without valid user ID");
                return Unauthorized("Invalid user session");
            }

            return await _proxyService.ForwardGetAsync("CoreService", $"{ServiceEndpoints.Auth.Profile}?userId={userId}");
        }
    }
}
