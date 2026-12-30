using System.Text.Json;
using System.Text.Json.Nodes;
using Application.Common.Configs;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services.Mcp;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace WebApi.Endpoints;

public class McpEndpoint : IEndpoint
{
    private const string ProtocolVersion = "2025-03-26";
    private const long MaxInlineBase64Bytes = 2 * 1024 * 1024;
    private const int DownloadExpiresInSeconds = 180;
    private const string LibrarySourceKey = "company";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    // Every tool here only reads. Without the hint, MCP clients assume a tool may change or delete data.
    private static readonly object ReadOnlyAnnotations = new { readOnlyHint = true };

    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        endpoint.MapPost("/mcp", HandleMcpRpcAsync)
            .AllowAnonymous()
            .WithTags("AI MCP")
            .WithName("Mcp.StreamableHttp")
            .WithSummary("BOD MCP Streamable HTTP endpoint (JSON-RPC 2.0, requires short-lived X-BOD-MCP-Token)")
            .ExcludeFromDescription();

        endpoint.MapGet("/api/mcp/files/download", DownloadSignedFileAsync)
            .AllowAnonymous()
            .WithTags("AI MCP")
            .WithName("Mcp.DownloadSignedFile")
            .WithSummary("Stream a private document file for the AI Agent using a short-lived signed token")
            .ExcludeFromDescription();

        return endpoint;
    }

    private static async Task<IResult> HandleMcpRpcAsync(
        HttpContext httpContext,
        IMcpTokenService tokenService,
        IPolicyRepository policyRepository,
        IEnumerable<IMcpDocumentSource> sources,
        IOptions<AppConfig> appConfigOptions,
        ILogger<McpEndpoint> logger,
        CancellationToken cancellationToken)
    {
        httpContext.Response.Headers.CacheControl = "no-store";

        var bearer = ExtractBearerToken(httpContext.Request.Headers.Authorization.FirstOrDefault());
        var principal = bearer is not null ? tokenService.ValidateMcpAccessToken(bearer) : null;
        if (principal is null)
            return Results.Json(JsonRpcError(null, -32001, "Unauthorized: valid short-lived MCP Bearer token is required."),
                JsonOptions, statusCode: StatusCodes.Status401Unauthorized);

        JsonNode? requestNode;
        try
        {
            requestNode = await JsonNode.ParseAsync(httpContext.Request.Body, cancellationToken: cancellationToken);
        }
        catch (JsonException)
        {
            return Results.Json(JsonRpcError(null, -32700, "Parse error: invalid JSON."),
                JsonOptions, statusCode: StatusCodes.Status400BadRequest);
        }

        if (requestNode is not JsonObject rpc)
            return Results.Json(JsonRpcError(null, -32600, "Invalid Request."),
                JsonOptions, statusCode: StatusCodes.Status400BadRequest);

        var idNode = rpc["id"]?.DeepClone();
        var method = rpc["method"]?.GetValue<string>();
        var paramsObj = rpc["params"] as JsonObject;

        if (string.IsNullOrWhiteSpace(method))
            return Results.Json(JsonRpcError(idNode, -32600, "Invalid Request: missing method."),
                JsonOptions, statusCode: StatusCodes.Status400BadRequest);

        // JSON-RPC notification (no id) -> 202 Accepted
        if (idNode is null && method.StartsWith("notifications/", StringComparison.Ordinal))
            return Results.StatusCode(StatusCodes.Status202Accepted);

        if (method == "initialize")
        {
            return Results.Json(JsonRpcResult(idNode, new
            {
                protocolVersion = ProtocolVersion,
                capabilities = new { tools = new { listChanged = false } },
                serverInfo = new { name = "bod-documents-mcp", version = "1.0.0" }
            }), JsonOptions);
        }

        if (method == "ping")
            return Results.Json(JsonRpcResult(idNode, new { }), JsonOptions);

        var policies = principal.IsSuperAdministrator
            ? new HashSet<string>(StringComparer.Ordinal)
            : (await policyRepository.GetAllPoliciesByUserId(principal.UserId)).ToHashSet(StringComparer.Ordinal);

        var caller = new McpCallerPermissions(
            principal.UserId,
            principal.IsSuperAdministrator,
            principal.MaxAccessLevel,
            policies);

        var accessibleSources = sources
            .Where(s => s.CanAccess(caller))
            .ToDictionary(s => s.SourceKey, StringComparer.OrdinalIgnoreCase);

        if (method == "tools/list")
        {
            if (accessibleSources.Count == 0)
                return Results.Json(JsonRpcResult(idNode, new { tools = Array.Empty<object>() }), JsonOptions);

            var allowedSourceKeys = accessibleSources.Keys.Order().ToArray();
            var tools = BuildToolDefinitions(allowedSourceKeys);
            return Results.Json(JsonRpcResult(idNode, new { tools }), JsonOptions);
        }

        if (method == "tools/call")
        {
            var toolName = paramsObj?["name"]?.GetValue<string>();
            var args = paramsObj?["arguments"] as JsonObject ?? new JsonObject();

            if (string.IsNullOrWhiteSpace(toolName))
                return Results.Json(JsonRpcError(idNode, -32602, "Invalid params: missing tool name."), JsonOptions);

            // Templates and images are documents of the company library, listed and fetched the same way.
            var kind = toolName switch
            {
                "list_templates" or "get_template" => McpDocumentKind.Template,
                "list_images" or "get_image" => McpDocumentKind.Image,
                _ => (McpDocumentKind?)null
            };
            if (kind is not null)
                args["source"] = LibrarySourceKey;

            if (toolName is "list_documents" or "list_templates" or "list_images")
                return await ExecuteListDocumentsAsync(idNode, toolName, kind, caller, accessibleSources, args, logger, cancellationToken);

            if (toolName is "get_document_file" or "get_template" or "get_image")
                return await ExecuteGetDocumentFileAsync(
                    idNode, toolName, kind, caller, accessibleSources, args, httpContext, tokenService, appConfigOptions.Value, logger, cancellationToken);

            return Results.Json(JsonRpcError(idNode, -32602, $"Unknown tool: {toolName}"), JsonOptions);
        }

        return Results.Json(JsonRpcError(idNode, -32601, $"Method not found: {method}"), JsonOptions);
    }

    private static async Task<IResult> ExecuteListDocumentsAsync(
        JsonNode? idNode,
        string toolName,
        McpDocumentKind? kind,
        McpCallerPermissions caller,
        Dictionary<string, IMcpDocumentSource> accessibleSources,
        JsonObject args,
        ILogger<McpEndpoint> logger,
        CancellationToken cancellationToken)
    {
        if (accessibleSources.Count == 0)
            return Results.Json(JsonRpcResult(idNode, ToolError("Access denied: user has no AI document read permissions.")), JsonOptions);

        var requestedSource = GetString(args, "source")?.ToLowerInvariant();
        var limit = Math.Clamp(GetInt(args, "limit") ?? 20, 1, 50);
        var filter = new McpDocumentListFilter(
            Search: GetString(args, "search"),
            Folder: GetString(args, "folder"),
            FileType: GetString(args, "fileType"),
            Year: GetInt(args, "year"),
            ProjectId: GetUlong(args, "projectId"),
            Limit: limit,
            Kind: kind);

        List<IMcpDocumentSource> targetSources;
        if (!string.IsNullOrWhiteSpace(requestedSource))
        {
            if (!accessibleSources.TryGetValue(requestedSource, out var singleSource))
                return Results.Json(JsonRpcResult(idNode, ToolError($"Access denied or unknown source '{requestedSource}'.")), JsonOptions);
            targetSources = [singleSource];
        }
        else
        {
            targetSources = accessibleSources.Values.ToList();
        }

        var allDocs = new List<McpDocumentSummary>();
        foreach (var source in targetSources)
        {
            var docs = await source.ListAsync(caller, filter, cancellationToken);
            allDocs.AddRange(docs);
        }

        var ordered = allDocs
            .OrderByDescending(d => d.UpdatedAt ?? DateTime.MinValue)
            .ThenByDescending(d => d.DocumentId)
            .Take(limit)
            .ToList();

        logger.LogInformation(
            "MCP {Tool} by User={UserId} Source={Source} Returned={Count}",
            toolName, caller.UserId, requestedSource ?? "all", ordered.Count);

        var payload = new
        {
            totalReturned = ordered.Count,
            availableSources = accessibleSources.Keys.Order().ToArray(),
            documents = ordered
        };

        return Results.Json(JsonRpcResult(idNode, new
        {
            content = new object[]
            {
                new { type = "text", text = JsonSerializer.Serialize(payload, JsonOptions) }
            },
            structuredContent = payload,
            isError = false
        }), JsonOptions);
    }

    private static async Task<IResult> ExecuteGetDocumentFileAsync(
        JsonNode? idNode,
        string toolName,
        McpDocumentKind? kind,
        McpCallerPermissions caller,
        Dictionary<string, IMcpDocumentSource> accessibleSources,
        JsonObject args,
        HttpContext httpContext,
        IMcpTokenService tokenService,
        AppConfig appConfig,
        ILogger<McpEndpoint> logger,
        CancellationToken cancellationToken)
    {
        var sourceKey = GetString(args, "source")?.ToLowerInvariant();
        var documentId = GetUlong(args, "documentId");
        var includeBase64 = GetBool(args, "includeBase64") ?? false;

        if (string.IsNullOrWhiteSpace(sourceKey) || documentId is not > 0)
            return Results.Json(JsonRpcResult(idNode, ToolError("Both 'source' and positive 'documentId' are required.")), JsonOptions);

        if (!accessibleSources.TryGetValue(sourceKey, out var source))
        {
            logger.LogWarning("MCP {Tool} denied for User={UserId} Source={Source} DocumentId={DocumentId}",
                toolName, caller.UserId, sourceKey, documentId);
            return Results.Json(JsonRpcResult(idNode, ToolError($"Access denied or unknown source '{sourceKey}'.")), JsonOptions);
        }

        var metadata = await source.GetFileMetadataAsync(caller, documentId.Value, cancellationToken);
        if (metadata is null)
        {
            logger.LogWarning("MCP {Tool} not found/denied for User={UserId} Source={Source} DocumentId={DocumentId}",
                toolName, caller.UserId, sourceKey, documentId);
            return Results.Json(JsonRpcResult(idNode, ToolError("Document not found, disabled for AI reading, or access denied.")), JsonOptions);
        }

        if (kind is not null && metadata.Kind != kind)
        {
            var expected = kind == McpDocumentKind.Template
                ? "a template (a Word, PowerPoint, Excel or PDF file in a template folder)"
                : "an image (PNG, JPG or WebP)";
            return Results.Json(JsonRpcResult(idNode, ToolError($"\"{metadata.FileName}\" is not {expected}. Use get_document_file for other documents.")), JsonOptions);
        }

        var downloadToken = tokenService.CreateFileDownloadToken(
            caller.UserId,
            metadata.Source,
            metadata.DocumentId,
            TimeSpan.FromSeconds(DownloadExpiresInSeconds));

        var baseUrl = ResolveBaseUrl(httpContext.Request, appConfig);
        var downloadUrl = $"{baseUrl}/api/mcp/files/download?token={Uri.EscapeDataString(downloadToken)}";

        string? base64Data = null;
        string? base64SkippedReason = null;
        if (includeBase64)
        {
            if (metadata.SizeBytes > MaxInlineBase64Bytes)
            {
                base64SkippedReason = "File exceeds 2 MiB inline limit; download via downloadUrl instead.";
            }
            else
            {
                var streamResult = await source.OpenFileStreamAsync(metadata.DocumentId, cancellationToken);
                if (streamResult is not null)
                {
                    await using var fileStream = streamResult.Stream;
                    using var memory = new MemoryStream();
                    await fileStream.CopyToAsync(memory, cancellationToken);
                    if (memory.Length <= MaxInlineBase64Bytes)
                        base64Data = Convert.ToBase64String(memory.ToArray());
                    else
                        base64SkippedReason = "File exceeds 2 MiB inline limit; download via downloadUrl instead.";
                }
            }
        }

        logger.LogInformation(
            "MCP {Tool} granted for User={UserId} Source={Source} DocumentId={DocumentId} File={FileName} InlineBase64={HasBase64}",
            toolName, caller.UserId, metadata.Source, metadata.DocumentId, metadata.FileName, base64Data != null);

        var payload = new
        {
            source = metadata.Source,
            documentId = metadata.DocumentId,
            fileName = metadata.FileName,
            contentType = metadata.ContentType,
            sizeBytes = metadata.SizeBytes,
            downloadUrl,
            expiresInSeconds = DownloadExpiresInSeconds,
            base64Included = base64Data != null,
            base64SkippedReason
        };

        var content = new List<object>
        {
            new { type = "text", text = JsonSerializer.Serialize(payload, JsonOptions) }
        };

        if (base64Data != null)
        {
            content.Add(new
            {
                type = "resource",
                resource = new
                {
                    uri = $"bod://documents/{metadata.Source}/{metadata.DocumentId}",
                    mimeType = metadata.ContentType,
                    blob = base64Data
                }
            });
        }

        return Results.Json(JsonRpcResult(idNode, new
        {
            content,
            structuredContent = payload,
            isError = false
        }), JsonOptions);
    }

    private static async Task<IResult> DownloadSignedFileAsync(
        [FromQuery] string? token,
        HttpContext httpContext,
        IMcpTokenService tokenService,
        IEnumerable<IMcpDocumentSource> sources,
        ILogger<McpEndpoint> logger,
        CancellationToken cancellationToken)
    {
        httpContext.Response.Headers.CacheControl = "private, no-store";

        var ticket = token is not null ? tokenService.ValidateFileDownloadToken(token) : null;
        if (ticket is null)
            return Results.Unauthorized();

        var source = sources.FirstOrDefault(s =>
            string.Equals(s.SourceKey, ticket.Source, StringComparison.OrdinalIgnoreCase));
        if (source is null)
            return Results.NotFound();

        var file = await source.OpenFileStreamAsync(ticket.DocumentId, cancellationToken);
        if (file is null)
            return Results.NotFound();

        logger.LogInformation(
            "MCP file streamed for User={UserId} Source={Source} DocumentId={DocumentId} File={FileName}",
            ticket.UserId, ticket.Source, ticket.DocumentId, file.FileName);

        return Results.File(file.Stream, file.ContentType, file.FileName, enableRangeProcessing: true);
    }

    private static object[] BuildToolDefinitions(string[] allowedSources) =>
        allowedSources.Contains(LibrarySourceKey, StringComparer.OrdinalIgnoreCase)
            ? [.. DocumentTools(allowedSources), .. LibraryFileTools()]
            : DocumentTools(allowedSources);

    private static object[] LibraryFileTools()
    {
        return
        [
            List("list_templates",
                "List the document templates (Word, PowerPoint, Excel, PDF) in the template folders of the company library synced from SharePoint. Use it to find the documentId for get_template."),
            Get("get_template",
                "Get a short-lived download URL (180s) for the original file of a template. Optionally set includeBase64=true to embed files <= 2 MiB inline as an MCP resource.",
                "Template documentId returned by list_templates."),
            List("list_images",
                "List the images (PNG, JPG, WebP) of the company library synced from SharePoint: product screenshots, photos, logos, diagrams. Use it to find the documentId for get_image."),
            Get("get_image",
                "Get a short-lived download URL (180s) for an image of the company library. Optionally set includeBase64=true to embed files <= 2 MiB inline as an MCP resource.",
                "Image documentId returned by list_images.")
        ];

        static object List(string name, string description) => new
        {
            name,
            description,
            annotations = ReadOnlyAnnotations,
            inputSchema = new
            {
                type = "object",
                properties = new Dictionary<string, object>
                {
                    ["search"] = new { type = "string", description = "Optional keyword matching title, summary, or file name." },
                    ["folder"] = new { type = "string", description = "Optional folder name filter." },
                    ["fileType"] = new { type = "string", description = "Optional file extension." },
                    ["limit"] = new { type = "integer", minimum = 1, maximum = 50, description = "Maximum number of files to return (default 20, max 50)." }
                }
            }
        };

        static object Get(string name, string description, string idDescription) => new
        {
            name,
            description,
            annotations = ReadOnlyAnnotations,
            inputSchema = new
            {
                type = "object",
                required = new[] { "documentId" },
                properties = new Dictionary<string, object>
                {
                    ["documentId"] = new { type = "integer", description = idDescription },
                    ["includeBase64"] = new { type = "boolean", description = "Optional. If true and file size <= 2 MiB, embeds the file as base64 in an MCP resource block in addition to downloadUrl." }
                }
            }
        };
    }

    private static object[] DocumentTools(string[] allowedSources) =>
    [
        new
        {
            name = "list_documents",
            description = "List BOD documents that the current authenticated user is authorized to read with AI (filtered by RBAC, access level, and allowAiRead). Use this first to discover documentId and source before calling get_document_file.",
            annotations = ReadOnlyAnnotations,
            inputSchema = new
            {
                type = "object",
                properties = new Dictionary<string, object>
                {
                    ["source"] = new
                    {
                        type = "string",
                        @enum = allowedSources,
                        description = "Optional document source filter."
                    },
                    ["search"] = new { type = "string", description = "Optional keyword matching title, summary, file name, or project." },
                    ["folder"] = new { type = "string", description = "Optional folder path, category name, or project code filter." },
                    ["fileType"] = new { type = "string", description = "Optional file extension such as PDF, PPTX, DOCX, XLSX." },
                    ["year"] = new { type = "integer", description = "Optional year filter (applicable to accounting documents)." },
                    ["projectId"] = new { type = "integer", description = "Optional project ID filter (applicable to project documents)." },
                    ["limit"] = new { type = "integer", minimum = 1, maximum = 50, description = "Maximum number of documents to return (default 20, max 50)." }
                }
            }
        },
        new
        {
            name = "get_document_file",
            description = "Get a short-lived download URL (180s) to fetch the original binary document file (PDF/PPTX/DOCX/XLSX) for parsing or OCR. Optionally set includeBase64=true to embed files <= 2 MiB inline as an MCP resource.",
            annotations = ReadOnlyAnnotations,
            inputSchema = new
            {
                type = "object",
                required = new[] { "source", "documentId" },
                properties = new Dictionary<string, object>
                {
                    ["source"] = new
                    {
                        type = "string",
                        @enum = allowedSources,
                        description = "Document source returned by list_documents."
                    },
                    ["documentId"] = new { type = "integer", description = "Document ID returned by list_documents." },
                    ["includeBase64"] = new { type = "boolean", description = "Optional. If true and file size <= 2 MiB, embeds the file as base64 in an MCP resource block in addition to downloadUrl." }
                }
            }
        }
    ];

    private static string ResolveBaseUrl(HttpRequest request, AppConfig appConfig)
    {
        if (!string.IsNullOrWhiteSpace(appConfig.SelfUrl))
            return appConfig.SelfUrl.TrimEnd('/');

        return $"{request.Scheme}://{request.Host}{request.PathBase}".TrimEnd('/');
    }

    private static string? ExtractBearerToken(string? authorizationHeader)
    {
        if (string.IsNullOrWhiteSpace(authorizationHeader))
            return null;

        const string prefix = "Bearer ";
        return authorizationHeader.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? authorizationHeader[prefix.Length..].Trim()
            : null;
    }

    private static string? GetString(JsonObject obj, string key) =>
        obj[key] is JsonValue v && v.TryGetValue<string>(out var s) && !string.IsNullOrWhiteSpace(s) ? s.Trim() : null;

    private static int? GetInt(JsonObject obj, string key) =>
        obj[key] is JsonValue v && v.TryGetValue<int>(out var i) ? i : null;

    private static ulong? GetUlong(JsonObject obj, string key) =>
        obj[key] is JsonValue v && v.TryGetValue<ulong>(out var u) ? u : null;

    private static bool? GetBool(JsonObject obj, string key) =>
        obj[key] is JsonValue v && v.TryGetValue<bool>(out var b) ? b : null;

    private static object ToolError(string message) => new
    {
        content = new object[] { new { type = "text", text = message } },
        isError = true
    };

    private static object JsonRpcResult(JsonNode? id, object result) => new
    {
        jsonrpc = "2.0",
        id,
        result
    };

    private static object JsonRpcError(JsonNode? id, int code, string message) => new
    {
        jsonrpc = "2.0",
        id,
        error = new { code, message }
    };
}
