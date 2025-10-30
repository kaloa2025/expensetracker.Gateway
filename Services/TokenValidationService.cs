using expenseTracker.Gateway.Configuration;
using expenseTracker.Gateway.Services.Interfaces;
using expenseTracker.Shared.Constants;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace expenseTracker.Gateway.Services
{
    public class TokenValidationService : ITokenValidationService
    {
        private readonly JwtConfiguration _jwtConfig;
        private readonly ILogger<TokenValidationService> _logger;

        public TokenValidationService(IOptions<JwtConfiguration> jwtConfig, ILogger<TokenValidationService> logger)
        {
            _jwtConfig = jwtConfig.Value;
            _logger = logger;
        }

        public async Task<ClaimsPrincipal?> ValidateTokenAsync(string token)
        {
            try
            {
                var tokenHandler = new JwtSecurityTokenHandler();
                var key = Encoding.UTF8.GetBytes(_jwtConfig.SecretKey);

                var validationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = true,
                    ValidIssuer = _jwtConfig.Issuer,
                    ValidateAudience = true,
                    ValidAudience = _jwtConfig.Audience,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                };

                var principal = tokenHandler.ValidateToken(token, validationParameters, out var validatedToken);

                _logger.LogDebug("Token validated successfully for user {UserId}",
                    principal.FindFirst(AppConstants.JwtClaimUserId)?.Value);

                return await Task.FromResult(principal);
            }
            catch (SecurityTokenExpiredException)
            {
                _logger.LogWarning("Token validation failed: Token has expired");
                return null;
            }
            catch (SecurityTokenInvalidSignatureException)
            {
                _logger.LogWarning("Token validation failed: Invalid signature");
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Token validation failed with unexpected error");
                return null;
            }
        }

        public int? GetUserIdFromToken(string token)
        {
            try
            {
                var principal = ValidateTokenAsync(token).GetAwaiter().GetResult();
                var userIdClaim = principal?.FindFirst(AppConstants.JwtClaimUserId)?.Value;
                return int.TryParse(userIdClaim, out var userId) ? userId : null;
            }
            catch
            {
                return null;
            }
        }

        public string? GetEmailFromToken(string token)
        {
            try
            {
                var principal = ValidateTokenAsync(token).GetAwaiter().GetResult();
                return principal?.FindFirst(AppConstants.JwtClaimEmail)?.Value;
            }
            catch
            {
                return null;
            }
        }

        public bool IsTokenExpired(string token)
        {
            try
            {
                var tokenHandler = new JwtSecurityTokenHandler();
                var jwt = tokenHandler.ReadJwtToken(token);
                return jwt.ValidTo <= DateTime.UtcNow;
            }
            catch
            {
                return true;
            }
        }
    }
}