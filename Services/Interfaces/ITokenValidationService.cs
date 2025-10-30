using System.Security.Claims;

namespace expenseTracker.Gateway.Services.Interfaces
{
    public interface ITokenValidationService
    {
        Task<ClaimsPrincipal?> ValidateTokenAsync(string token);
        int? GetUserIdFromToken(string token);
        string? GetEmailFromToken(string token);
        bool IsTokenExpired(string token);
    }
}
