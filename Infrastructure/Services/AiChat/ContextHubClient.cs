using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Application.Common.Configs;
using Application.Interfaces.Services.AiChat;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services.AiChat;

public sealed class ContextHubClient(HttpClient httpClient, IOptions<AiKnowledgeConfig> options) : IContextHubClient
{
    private const int MaxErrorChars = 300;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(options.Value.ApiKey) &&
        Uri.TryCreate(options.Value.BaseUrl, UriKind.Absolute, out var uri) &&
        uri.Scheme is "https" or "http";

    public async Task<ContextHubIdentity> GetIdentityAsync(CancellationToken cancellationToken)
    {
        var body = await SendAsync<IdentityBody>(HttpMethod.Get, "/identity", null, cancellationToken);
        return body?.Org?.Id is { Length: > 0 } organizationId
            ? new ContextHubIdentity(organizationId, body.Principal?.Scopes ?? [])
            : throw UnexpectedAnswer("/identity");
    }

    public async Task<ContextHubJob> PutDocumentAsync(ContextHubDocument document, CancellationToken cancellationToken)
    {
        var payload = new
        {
            document.Source,
            document.ExternalId,
            document.Title,
            Body = document.File is null ? document.Text : null,
            Media = document.File is null
                ? null
                : new
                {
                    Data = Convert.ToBase64String(document.File),
                    Filename = document.FileName,
                    MediaType = document.ContentType
                },
            UpdatedAt = document.UpdatedAt?.ToUniversalTime().ToString("O"),
            Metadata = new { Folder = document.SearchFields }
        };
        var body = await SendAsync<JobEnvelope>(HttpMethod.Post, "/documents", payload, cancellationToken);
        return ToJob(body) ?? throw UnexpectedAnswer("/documents");
    }

    public async Task<ContextHubJob?> GetJobAsync(string jobId, CancellationToken cancellationToken) =>
        ToJob(await SendAsync<JobEnvelope>(
            HttpMethod.Get, $"/jobs/{Uri.EscapeDataString(jobId)}", null, cancellationToken, missingIsNull: true));

    public async Task DeleteDocumentAsync(string documentId, CancellationToken cancellationToken) =>
        await SendAsync<JsonElement?>(
            HttpMethod.Delete, $"/documents/{Uri.EscapeDataString(documentId)}", null, cancellationToken, missingIsNull: true);

    public async Task<IReadOnlyList<ContextHubPassage>> SearchAsync(
        string task,
        IReadOnlyCollection<string> sources,
        int limit,
        int tokenBudget,
        CancellationToken cancellationToken)
    {
        // An empty list means "every source" to ContextHub.
        if (sources.Count == 0)
            return [];

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, options.Value.SearchTimeoutSeconds)));

        var body = await SendAsync<QueryBody>(
            HttpMethod.Post, "/context/query", new { task, sources, limit, tokenBudget }, timeout.Token, callerToken: cancellationToken);
        return (body?.Documents ?? [])
            .Where(d => !string.IsNullOrEmpty(d.Provenance?.ParentId) && !string.IsNullOrWhiteSpace(d.Text))
            .Select(d => new ContextHubPassage(d.Provenance!.ParentId!, d.Text!, d.Score, d.Redacted))
            .ToList();
    }

    private async Task<T?> SendAsync<T>(
        HttpMethod method,
        string path,
        object? payload,
        CancellationToken cancellationToken,
        bool missingIsNull = false,
        CancellationToken? callerToken = null)
    {
        var config = options.Value;
        using var request = new HttpRequestMessage(method, $"{config.BaseUrl.Trim().TrimEnd('/')}{path}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", config.ApiKey?.Trim());
        if (payload is not null)
            request.Content = JsonContent.Create(payload, options: JsonOptions);

        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (missingIsNull && response.StatusCode == HttpStatusCode.NotFound)
                return default;
            if (!response.IsSuccessStatusCode)
            {
                var error = await ReadErrorAsync(response, cancellationToken);
                throw new ContextHubException(
                    $"ContextHub answered {(int)response.StatusCode} to {method} {path}: {error}",
                    response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.NotFound or HttpStatusCode.Conflict
                        or HttpStatusCode.RequestEntityTooLarge or HttpStatusCode.UnprocessableEntity);
            }

            return await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException &&
                                   !(callerToken ?? cancellationToken).IsCancellationRequested)
        {
            throw new ContextHubException($"ContextHub did not answer {method} {path}: {ex.Message}", false, ex);
        }
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var text = await response.Content.ReadAsStringAsync(cancellationToken);
        try
        {
            text = JsonSerializer.Deserialize<ErrorBody>(text, JsonOptions)?.Error ?? text;
        }
        catch (JsonException)
        {
            // A proxy answered with something other than JSON.
        }

        return text.Length > MaxErrorChars ? text[..MaxErrorChars] : text;
    }

    private static ContextHubJob? ToJob(JobEnvelope? envelope) =>
        envelope?.Job is { Id.Length: > 0, State.Length: > 0 } job
            ? new ContextHubJob(job.Id, job.State, job.Result?.DocumentId, job.Error)
            : null;

    private static ContextHubException UnexpectedAnswer(string path) =>
        new($"ContextHub sent an unexpected answer to {path}.", false);

    private sealed record IdentityBody(IdentityOrg? Org, IdentityPrincipal? Principal);
    private sealed record IdentityOrg(string? Id);
    private sealed record IdentityPrincipal(List<string>? Scopes);
    private sealed record JobEnvelope(JobBody? Job);
    private sealed record JobBody(string? Id, string? State, JobResult? Result, string? Error);
    private sealed record JobResult(string? DocumentId);
    private sealed record QueryBody(List<QueryItem>? Documents);
    private sealed record QueryItem(string? Text, double Score, bool Redacted, QueryProvenance? Provenance);
    private sealed record QueryProvenance(string? ParentId);
    private sealed record ErrorBody(string? Error);
}
