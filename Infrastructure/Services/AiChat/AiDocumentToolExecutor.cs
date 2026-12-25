using System.Text.Json;
using System.Text.Json.Nodes;
using Application.Interfaces.Services.AiChat;
using Application.Interfaces.Services.Mcp;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services.AiChat;

public sealed class AiDocumentToolExecutor(
    IEnumerable<IMcpDocumentSource> sources,
    MebiCoreDbContext db,
    AiBusinessToolExecutor businessTools,
    AiSalesToolExecutor salesTools,
    ILogger<AiDocumentToolExecutor> logger)
    : IAiDocumentToolExecutor
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public IReadOnlyList<AiToolDefinition> GetToolDefinitions(McpCallerPermissions caller)
    {
        var tools = new List<AiToolDefinition>(3)
        {
            new(
                Name: "get_current_user",
                Description: "Get basic profile and role information of the currently authenticated BOD user who is chatting (fullName, nickName, userName, email, gender, roles, isSuperAdministrator, documentAccessLevel, accessibleDocumentSources). Call this when you need to address the user properly or understand their role and access scope.",
                ParametersSchema: new
                {
                    type = "object",
                    properties = new { }
                })
        };

        var allowedSourceKeys = sources
            .Where(s => s.CanAccess(caller))
            .Select(s => s.SourceKey)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (allowedSourceKeys.Length == 0)
            return [.. tools, .. businessTools.GetToolDefinitions(caller), .. salesTools.GetToolDefinitions(caller)];

        tools.Add(new AiToolDefinition(
            Name: "list_documents",
            Description: "Search and list BOD documents that the current user is authorized to read (company library, project documents, accounting documents). Call this first to find matching documentId and source before calling get_document_file.",
            ParametersSchema: new
            {
                type = "object",
                properties = new
                {
                    source = new
                    {
                        type = "string",
                        @enum = allowedSourceKeys,
                        description = "Optional document source filter."
                    },
                    search = new
                    {
                        type = "string",
                        description = "Optional keyword matching document title, summary, or file name."
                    },
                    folder = new
                    {
                        type = "string",
                        description = "Optional folder/category name filter."
                    },
                    fileType = new
                    {
                        type = "string",
                        description = "Optional file type filter (e.g., PDF, DOCX, PPTX, XLSX)."
                    },
                    year = new
                    {
                        type = "integer",
                        description = "Optional year filter (applicable to accounting documents)."
                    },
                    projectId = new
                    {
                        type = "integer",
                        description = "Optional project ID filter (applicable to project documents)."
                    },
                    limit = new
                    {
                        type = "integer",
                        minimum = 1,
                        maximum = 50,
                        description = "Maximum number of documents to return (default 20)."
                    }
                }
            }));

        tools.Add(new AiToolDefinition(
            Name: "get_document_file",
            Description: "Read an authorized BOD document's content. Returns extracted text for Office/text files (DOCX, PPTX, XLSX, TXT, CSV, JSON, MD) or attaches the original file (PDF, PNG, JPG, WEBP) using OpenAI standard file/image_url format.",
            ParametersSchema: new
            {
                type = "object",
                required = new[] { "source", "documentId" },
                properties = new
                {
                    source = new
                    {
                        type = "string",
                        @enum = allowedSourceKeys,
                        description = "Document source returned by list_documents."
                    },
                    documentId = new
                    {
                        type = "integer",
                        description = "Document ID returned by list_documents."
                    }
                }
            }));

        tools.AddRange(businessTools.GetToolDefinitions(caller));
        tools.AddRange(salesTools.GetToolDefinitions(caller));
        return tools;
    }

    public Task<string?> FindProblemBeforeApprovalAsync(
        McpCallerPermissions caller,
        string toolName,
        string? argumentsJson,
        CancellationToken cancellationToken) =>
        businessTools.FindProblemBeforeApprovalAsync(caller, toolName, argumentsJson, cancellationToken);

    public Task<AiApprovalPrompt> DescribeApprovalAsync(
        McpCallerPermissions caller,
        string toolName,
        string? argumentsJson,
        CancellationToken cancellationToken) =>
        businessTools.DescribeApprovalAsync(caller, toolName, argumentsJson, cancellationToken);

    public async Task<AiToolExecutionResult> ExecuteAsync(
        McpCallerPermissions caller,
        string toolName,
        string? argumentsJson,
        CancellationToken cancellationToken)
    {
        var accessibleSources = sources
            .Where(s => s.CanAccess(caller))
            .ToDictionary(s => s.SourceKey, StringComparer.OrdinalIgnoreCase);

        if (string.Equals(toolName, "get_current_user", StringComparison.OrdinalIgnoreCase))
            return await ExecuteGetCurrentUserAsync(caller, accessibleSources, cancellationToken);

        if (businessTools.Handles(toolName))
            return await businessTools.ExecuteAsync(caller, toolName, argumentsJson, cancellationToken);

        if (salesTools.Handles(toolName))
            return await salesTools.ExecuteAsync(caller, toolName, argumentsJson, cancellationToken);

        if (accessibleSources.Count == 0)
            return ErrorResult("Access denied: user has no AI document read permissions.");

        JsonObject args;
        try
        {
            args = string.IsNullOrWhiteSpace(argumentsJson)
                ? new JsonObject()
                : JsonNode.Parse(argumentsJson) as JsonObject ?? new JsonObject();
        }
        catch (JsonException)
        {
            return ErrorResult("Invalid tool arguments JSON.");
        }

        return toolName switch
        {
            "list_documents" => await ExecuteListDocumentsAsync(caller, accessibleSources, args, cancellationToken),
            "get_document_file" => await ExecuteGetDocumentFileAsync(caller, accessibleSources, args, cancellationToken),
            _ => ErrorResult($"Unknown tool: {toolName}")
        };
    }

    private async Task<AiToolExecutionResult> ExecuteGetCurrentUserAsync(
        McpCallerPermissions caller,
        Dictionary<string, IMcpDocumentSource> accessibleSources,
        CancellationToken cancellationToken)
    {
        var user = await db.Users.AsNoTracking()
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == caller.UserId, cancellationToken);

        if (user is null)
            return ErrorResult("Current user profile not found.");

        var roles = user.UserRoles
            .Where(ur => ur.Role is not null && ur.Role.IsActive)
            .Select(ur => new
            {
                code = ur.Role.Code,
                name = ur.Role.Name
            })
            .ToArray();

        var payload = new
        {
            userId = user.Id,
            fullName = user.FullName,
            nickName = user.NickName,
            userName = user.UserName,
            email = user.Email,
            gender = user.Gender.ToString(),
            roles,
            isSuperAdministrator = caller.IsSuperAdministrator,
            documentAccessLevel = caller.MaxAccessLevel.ToString(),
            accessibleDocumentSources = accessibleSources.Keys.Order(StringComparer.OrdinalIgnoreCase).ToArray()
        };

        return new AiToolExecutionResult(JsonSerializer.Serialize(payload, JsonOptions));
    }

    private async Task<AiToolExecutionResult> ExecuteListDocumentsAsync(
        McpCallerPermissions caller,
        Dictionary<string, IMcpDocumentSource> accessibleSources,
        JsonObject args,
        CancellationToken cancellationToken)
    {
        var requestedSource = GetString(args, "source")?.ToLowerInvariant();
        var limit = Math.Clamp(GetInt(args, "limit") ?? 20, 1, 50);
        var filter = new McpDocumentListFilter(
            Search: GetString(args, "search"),
            Folder: GetString(args, "folder"),
            FileType: GetString(args, "fileType"),
            Year: GetInt(args, "year"),
            ProjectId: GetUlong(args, "projectId"),
            Limit: limit);

        IEnumerable<IMcpDocumentSource> targetSources;
        if (!string.IsNullOrWhiteSpace(requestedSource))
        {
            if (!accessibleSources.TryGetValue(requestedSource, out var matchedSource))
                return ErrorResult($"Access denied or unknown source '{requestedSource}'.");

            targetSources = [matchedSource];
        }
        else
        {
            targetSources = accessibleSources.Values;
        }

        var items = new List<McpDocumentSummary>();
        foreach (var source in targetSources)
        {
            try
            {
                var found = await source.ListAsync(caller, filter, cancellationToken);
                items.AddRange(found);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "AI tool list_documents failed on source {SourceKey} for user {UserId}", source.SourceKey, caller.UserId);
            }
        }

        var ordered = items
            .OrderByDescending(x => x.UpdatedAt ?? DateTime.MinValue)
            .ThenByDescending(x => x.DocumentId)
            .Take(limit)
            .ToList();

        var payload = new
        {
            totalReturned = ordered.Count,
            availableSources = accessibleSources.Keys.Order().ToArray(),
            documents = ordered
        };

        return new AiToolExecutionResult(JsonSerializer.Serialize(payload, JsonOptions));
    }

    private async Task<AiToolExecutionResult> ExecuteGetDocumentFileAsync(
        McpCallerPermissions caller,
        Dictionary<string, IMcpDocumentSource> accessibleSources,
        JsonObject args,
        CancellationToken cancellationToken)
    {
        var sourceKey = GetString(args, "source")?.ToLowerInvariant();
        var documentId = GetUlong(args, "documentId");

        if (string.IsNullOrWhiteSpace(sourceKey) || documentId is null or 0)
            return ErrorResult("Both 'source' and positive 'documentId' are required.");

        if (!accessibleSources.TryGetValue(sourceKey, out var source))
            return ErrorResult($"Access denied or unknown source '{sourceKey}'.");

        var metadata = await source.GetFileMetadataAsync(caller, documentId.Value, cancellationToken);
        if (metadata is null)
            return FileErrorResult("not_found", $"Document '{sourceKey}:{documentId.Value}' not found or not accessible to this user.",
                sourceKey, documentId.Value);

        McpDocumentStreamResult? fileStreamResult;
        try
        {
            fileStreamResult = await source.OpenFileStreamAsync(documentId.Value, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "AI tool get_document_file failed to stream {Source}:{DocumentId} for user {UserId}",
                sourceKey, documentId.Value, caller.UserId);
            return FileErrorResult("read_failed", "Failed to read file content from storage.",
                sourceKey, documentId.Value, metadata.FileName);
        }

        if (fileStreamResult is null)
            return FileErrorResult("file_missing", "File binary content is unavailable in storage.",
                sourceKey, documentId.Value, metadata.FileName);

        await using var stream = fileStreamResult.Stream;
        var extracted = await DocumentContentExtractor.ExtractAsync(
            stream,
            fileStreamResult.FileName,
            fileStreamResult.ContentType,
            fileStreamResult.SizeBytes,
            cancellationToken);

        var payload = new
        {
            source = metadata.Source,
            documentId = metadata.DocumentId,
            fileName = metadata.FileName,
            contentType = metadata.ContentType,
            sizeBytes = metadata.SizeBytes,
            deliveryMode = extracted.Mode,
            truncated = extracted.Truncated,
            content = extracted.ExtractedText,
            note = extracted.Note
        };

        return new AiToolExecutionResult(
            JsonSerializer.Serialize(payload, JsonOptions),
            extracted.FileAttachment);
    }

    private static AiToolExecutionResult ErrorResult(string error) =>
        new(JsonSerializer.Serialize(new { error }, JsonOptions));

    /// <summary>The chat card picks its message from <paramref name="errorCode"/>. Pass the file name only once access is checked.</summary>
    private static AiToolExecutionResult FileErrorResult(
        string errorCode, string error, string source, ulong documentId, string? fileName = null) =>
        new(JsonSerializer.Serialize(new { error, errorCode, source, documentId, fileName }, JsonOptions));

    internal static string? GetString(JsonObject obj, string key)
    {
        if (!obj.TryGetPropertyValue(key, out var node) || node is null)
            return null;
        try { return node.GetValue<string>()?.Trim(); }
        catch { return null; }
    }

    internal static int? GetInt(JsonObject obj, string key)
    {
        if (!obj.TryGetPropertyValue(key, out var node) || node is null)
            return null;
        if (node is JsonValue v)
        {
            if (v.TryGetValue<int>(out var i)) return i;
            if (v.TryGetValue<string>(out var s) && int.TryParse(s, out var parsed)) return parsed;
        }
        return null;
    }

    internal static ulong? GetUlong(JsonObject obj, string key)
    {
        if (!obj.TryGetPropertyValue(key, out var node) || node is null)
            return null;
        if (node is JsonValue v)
        {
            if (v.TryGetValue<ulong>(out var u)) return u;
            if (v.TryGetValue<long>(out var l) && l >= 0) return (ulong)l;
            if (v.TryGetValue<string>(out var s) && ulong.TryParse(s, out var parsed)) return parsed;
        }
        return null;
    }
}
