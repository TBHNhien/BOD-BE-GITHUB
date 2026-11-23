using Application.Common.Constants;
using Application.Interfaces.Services;

namespace WebApi.Services;

public class ClientInfoService(IHttpContextAccessor httpContextAccessor) : IClientInfoService
{
    public string? IpAddress => Truncate(
        httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString(),
        AuditLogConstants.MaxIpAddressLength);

    public string? UserAgent => Truncate(
        httpContextAccessor.HttpContext?.Request.Headers.UserAgent.ToString(),
        AuditLogConstants.MaxUserAgentLength);

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        return value.Length <= maxLength ? value : value[..maxLength];
    }
}
