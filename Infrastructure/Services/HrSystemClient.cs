using System.Net;
using System.Text.Json;
using Application.Common.Configs;
using Application.Handlers.Hr.DTOs;
using Application.Interfaces.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services;

public class HrSystemClient(
    HttpClient httpClient,
    IOptions<HrSyncConfig> options,
    ILogger<HrSystemClient> logger
) : IHrSystemClient
{
    private const string ApiKeyHeaderName = "X-Api-Key";
    private const string DepartmentsEndpoint = "/api/internal/hr/departments";
    private const string EmployeesEndpoint = "/api/internal/hr/employees";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<List<HrExternalDepartmentItem>> GetDepartmentsAsync(
        CancellationToken cancellationToken = default)
    {
        var data = await SendGetAsync<HrExternalDepartmentListData>(DepartmentsEndpoint, cancellationToken);
        return data?.Items ?? [];
    }

    public async Task<HrExternalEmployeePageData> GetEmployeesPageAsync(
        int page,
        int pageSize,
        DateTime? updatedSinceUtc,
        CancellationToken cancellationToken = default)
    {
        var queryParts = new List<string>
        {
            $"page={page}",
            $"pageSize={pageSize}",
            "includeResigned=true",
            "includeDeleted=true"
        };

        if (updatedSinceUtc.HasValue)
        {
            var utc = updatedSinceUtc.Value.Kind == DateTimeKind.Utc
                ? updatedSinceUtc.Value
                : updatedSinceUtc.Value.ToUniversalTime();
            queryParts.Add($"updatedSince={Uri.EscapeDataString(utc.ToString("O"))}");
        }

        var path = $"{EmployeesEndpoint}?{string.Join("&", queryParts)}";
        var data = await SendGetAsync<HrExternalEmployeePageData>(path, cancellationToken);
        return data ?? new HrExternalEmployeePageData { Page = page, PageSize = pageSize };
    }

    private async Task<T?> SendGetAsync<T>(string relativePath, CancellationToken cancellationToken)
    {
        var config = options.Value;
        if (string.IsNullOrWhiteSpace(config.BaseUrl))
            throw new InvalidOperationException("HrSyncConfig:BaseUrl is not configured.");

        if (string.IsNullOrWhiteSpace(config.ApiKey))
            throw new InvalidOperationException("HrSyncConfig:ApiKey is not configured.");

        var baseUri = new Uri(config.BaseUrl.TrimEnd('/') + "/");
        var requestUri = new Uri(baseUri, relativePath.TrimStart('/'));

        using var request = new HttpRequestMessage(HttpMethod.Get, requestUri);
        request.Headers.Add(ApiKeyHeaderName, config.ApiKey);

        using var response = await httpClient.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            logger.LogError("HR System API returned 401 Unauthorized for {Path}. Check HrSyncConfig:ApiKey.", relativePath);
            throw new UnauthorizedAccessException("HR System rejected X-Api-Key (401 Unauthorized).");
        }

        var payload = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var truncated = payload.Length > 500 ? payload[..500] : payload;
            logger.LogError(
                "HR System API call failed for {Path} with status {StatusCode}: {Body}",
                relativePath, (int)response.StatusCode, truncated);
            throw new HttpRequestException(
                $"HR System API returned HTTP {(int)response.StatusCode} for {relativePath}.");
        }

        var envelope = JsonSerializer.Deserialize<HrExternalEnvelope<T>>(payload, JsonOptions);
        if (envelope == null)
            throw new InvalidOperationException($"Empty or unreadable JSON payload from HR System at {relativePath}.");

        if (!envelope.Result)
            throw new InvalidOperationException(
                $"HR System returned unsuccessful response ({envelope.StatusCode}): {envelope.Message}");

        return envelope.Data;
    }
}
