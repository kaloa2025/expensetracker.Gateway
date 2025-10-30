using Microsoft.AspNetCore.Mvc;

namespace expenseTracker.Gateway.Services.Interfaces
{
    public interface IProxyService
    {
        Task<IActionResult> ForwardAsync(string serviceName, string path, object? body = null, HttpMethod? method = null);
        Task<IActionResult> ForwardGetAsync(string serviceName, string path, object? queryParams = null);
        Task<IActionResult> ForwardPostAsync(string serviceName, string path, object body);
        Task<IActionResult> ForwardPutAsync(string serviceName, string path, object body);
        Task<IActionResult> ForwardDeleteAsync(string serviceName, string path);
    }
}
