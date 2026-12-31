using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Application.Common.Configs;
using Application.Interfaces.Services;
using Application.Interfaces.Services.AiChat;
using Application.Interfaces.Services.Mcp;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;

namespace Infrastructure.Services;

public partial class AiChatClient(
    HttpClient httpClient,
    IOptions<AiChatConfig> options,
    IAiDocumentToolExecutor toolExecutor,
    IMemoryCachingService cache,
    ILogger<AiChatClient> logger)
    : IAiChatClient
{
    private const int MaxToolRounds = 8;
    // A streamed turn may work through a whole customer list. Rounds that only show cards do not count as tool rounds,
    // so the requests have their own limit.
    private const int MaxStreamToolRounds = 24;
    private const int MaxStreamRequests = 48;
    private static readonly TimeSpan MaxStreamToolTime = TimeSpan.FromMinutes(10);
    private const string LastRoundNote =
        "This step only: no tools or cards are available, they are back with the user's next message. Finish your answer now in plain text with what you already have. If part of the request is not done yet, list exactly what is left and offer to continue. Never say that something was shown, saved or sent unless it already was.";
    private const string ConfirmToolName = "ui_confirm";
    private const string FileCardToolName = "ui_file_card";
    private const string ApprovalExecutingMarker = "__executing__";
    private const int MaxHistoryTotalChars = 24_000;
    private const int MaxHistoryTurnChars = 4_000;
    private const int MaxInlineFileBase64Chars = 28 * 1024 * 1024; // ~20 MiB raw file
    // Diwus takes 4 images and 4 documents a message, and 32 MiB a request.
    private const int MaxToolFilesPerMessage = 4;
    private const int MaxToolFileCharsPerStep = 24 * 1024 * 1024;
    // The dashboard still offers it, to draw the cards of old chats; the steps of ui_bod_view replaced it.
    private const string RetiredUpgradePathToolName = "ui_upgrade_path";
    // The dashboard sends its OpenUI Lang prompt as a context item with this description. The AI then writes these cards in
    // its reply text, so the tools they replace are not offered. Without the item, every card stays a tool call.
    private const string OpenUiContextDescription = "openui-lang";
    private const int MaxOpenUiPromptChars = 20_000;
    private static readonly Dictionary<string, string> OpenUiCardsByTool = new(StringComparer.Ordinal)
    {
        ["ui_table"] = "Table",
        ["ui_list"] = "List",
        ["ui_card"] = "Card",
        ["ui_product_card"] = "ProductCard",
        ["ui_chart"] = "Chart",
        ["ui_stats"] = "Stats",
        ["ui_compare"] = "Compare",
        ["ui_steps"] = "Steps",
        ["ui_timeline"] = "Timeline",
        ["ui_workflow"] = "Workflow",
        ["ui_markdown"] = "Markdown",
        ["ui_consultation_plan"] = "ConsultationPlan",
        ["ui_bod_view"] = "BodView"
    };

    private static readonly HashSet<string> AllowedInputFileMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "application/pdf",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        "application/vnd.openxmlformats-officedocument.presentationml.presentation",
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        "text/plain",
        "text/markdown",
        "text/csv",
        "application/json",
        "application/xml",
        "text/xml"
    };

    public async Task<AiChatResult> SendAsync(
        string message,
        IReadOnlyList<AiChatImage> images,
        CancellationToken cancellationToken,
        McpCallerPermissions? toolCaller = null,
        AiChatThread? thread = null)
    {
        var config = options.Value;
        var apiKey = config.ApiKey?.Trim();
        if (string.IsNullOrEmpty(apiKey) || apiKey.Any(char.IsWhiteSpace) ||
            string.IsNullOrWhiteSpace(config.Model) ||
            !Uri.TryCreate(config.BaseUrl, UriKind.Absolute, out var baseUri) ||
            baseUri.Scheme != Uri.UriSchemeHttps || baseUri.UserInfo.Length != 0)
        {
            logger.LogWarning("AI chat configuration is missing or invalid");
            return new AiChatResult(null, HttpStatusCode.ServiceUnavailable);
        }

        object content = message;
        var imageContentTypes = new List<string>(images.Count);
        if (images.Count > 0)
        {
            var parts = new List<ChatContentPart>(images.Count + 1)
            {
                new("text", Text: message)
            };
            foreach (var image in images)
            {
                var (dataUrl, mimeType, status) = await ReadImageDataUrlAsync(image, cancellationToken);
                if (dataUrl is null || mimeType is null)
                    return new AiChatResult(null, status);

                imageContentTypes.Add(mimeType);
                parts.Add(new ChatContentPart("image_url", ImageUrl: new ChatImageUrl(dataUrl)));
            }
            content = parts;
        }

        var openAiTools = toolCaller is not null
            ? toolExecutor.GetToolDefinitions(toolCaller)
                .Where(t => !t.RequiresApproval) // this REST path has no approval card
                .Select(t => new ChatTool("function", new ChatToolFunction(t.Name, t.Description, t.ParametersSchema)))
                .ToArray()
            : [];
        var offeredToolNames = openAiTools.Select(t => t.Function.Name).ToHashSet(StringComparer.Ordinal);

        var openAiUserId = toolCaller is not null ? $"bod-user-{toolCaller.UserId}" : null;
        var activeExternalThreadId = string.IsNullOrWhiteSpace(thread?.ExternalThreadId) ? null : thread.ExternalThreadId.Trim();
        var messages = StartMessages();
        var endpointUri = new Uri(baseUri, "/v1/chat/completions");

        // A named thread holds the history; a new one gets the saved turns with the first message.
        List<object> StartMessages()
        {
            var start = new List<object>();
            if (activeExternalThreadId is null && BuildEarlierTurnsMessage(thread?.SavedTurns) is { } earlier)
                start.Add(earlier);
            start.Add(new ChatUserMessage("user", content));
            return start;
        }

        try
        {
            for (var round = 0; round <= MaxToolRounds; round++)
            {
                var allowTools = openAiTools.Length > 0 && round < MaxToolRounds;
                var requestBody = new ChatRequest(
                    config.Model,
                    messages,
                    User: openAiUserId,
                    Tools: allowTools ? openAiTools : null,
                    ToolChoice: allowTools ? "auto" : null);

                using var request = new HttpRequestMessage(HttpMethod.Post, endpointUri);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
                if (!string.IsNullOrWhiteSpace(activeExternalThreadId))
                    request.Headers.TryAddWithoutValidation("X-Thread-Id", activeExternalThreadId);
                request.Content = JsonContent.Create(requestBody);

                var roundTimer = Stopwatch.StartNew();
                using var response = await httpClient.SendAsync(request, cancellationToken);
                if (IsThreadLost(response, round, activeExternalThreadId))
                {
                    logger.LogWarning("The AI service no longer has the chat thread of user {UserId}; starting a new one", toolCaller?.UserId);
                    activeExternalThreadId = null;
                    messages = StartMessages();
                    round = -1; // Once: without a thread, a second 404 is an error.
                    continue;
                }

                if (TryExtractResponseThreadId(response) is { } returnedThreadId)
                    activeExternalThreadId = returnedThreadId;

                if (!response.IsSuccessStatusCode)
                {
                    logger.LogWarning("AI chat returned HTTP {StatusCode} on round {Round}", (int)response.StatusCode, round);
                    return new AiChatResult(null, response.StatusCode == HttpStatusCode.TooManyRequests
                        ? HttpStatusCode.TooManyRequests
                        : HttpStatusCode.BadGateway);
                }

                if (activeExternalThreadId is not null)
                    DropSentFiles(messages);

                var body = await response.Content.ReadFromJsonAsync<ChatResponse>(cancellationToken);
                var replyMessage = body?.Choices?.FirstOrDefault()?.Message;
                LogRound(response, round, toolCaller?.UserId, replyMessage?.ToolCalls?.Length ?? 0, roundTimer.Elapsed);
                if (replyMessage is null)
                {
                    logger.LogWarning("AI chat returned empty choice message on round {Round}", round);
                    return new AiChatResult(null, HttpStatusCode.BadGateway);
                }

                if (allowTools && toolCaller is not null && replyMessage.ToolCalls is { Length: > 0 } toolCalls)
                {
                    messages.Add(new ChatAssistantToolMessage("assistant", replyMessage.Content, toolCalls));

                    var attachments = new List<AiToolFileAttachment>();
                    foreach (var toolCall in toolCalls)
                    {
                        var toolName = toolCall.Function?.Name ?? string.Empty;
                        if (!offeredToolNames.Contains(toolName))
                        {
                            // The AI can name a tool it was not given, such as an email that needs the user's approval.
                            logger.LogWarning("AI tool {ToolName} was not offered to user {UserId} and did not run", toolName, toolCaller.UserId);
                            messages.Add(new ChatToolResultMessage("tool", toolCall.Id, JsonSerializer.Serialize(
                                new { error = $"The tool \"{toolName}\" is not available here. Nothing was done or sent." }, StreamJsonOptions)));
                            continue;
                        }

                        logger.LogInformation("Executing AI document tool {ToolName} (round {Round}) for user {UserId}",
                            toolName, round + 1, toolCaller.UserId);

                        var toolResult = await toolExecutor.ExecuteAsync(
                            toolCaller,
                            toolName,
                            toolCall.Function?.Arguments,
                            cancellationToken);
                        toolResult = WithinStepLimit(toolResult, attachments);

                        messages.Add(new ChatToolResultMessage("tool", toolCall.Id, toolResult.ContentJson));

                        if (toolResult.FileAttachment is not null)
                            attachments.Add(toolResult.FileAttachment);
                    }

                    messages.AddRange(BuildAttachmentMessages(attachments));

                    continue;
                }

                var reply = replyMessage.Content;
                if (!string.IsNullOrWhiteSpace(reply) && !reply.Contains('\0'))
                {
                    var generatedFiles = ExtractGeneratedFiles(reply);
                    return new AiChatResult(reply, HttpStatusCode.OK, imageContentTypes, activeExternalThreadId, generatedFiles);
                }

                logger.LogWarning("AI chat returned no usable answer on round {Round}", round);
                return new AiChatResult(null, HttpStatusCode.BadGateway);
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("AI chat request timed out");
            return new AiChatResult(null, HttpStatusCode.GatewayTimeout);
        }
        catch (HttpRequestException)
        {
            logger.LogWarning("AI chat request failed at the HTTP transport");
        }
        catch (JsonException)
        {
            logger.LogWarning("AI chat returned invalid JSON");
        }

        return new AiChatResult(null, HttpStatusCode.BadGateway);
    }

    public async Task<AgUiStreamResult> StreamAgUiAsync(
        AgUiRunAgentInput input,
        McpCallerPermissions toolCaller,
        Func<AgUiEvent, CancellationToken, Task> emitEventAsync,
        CancellationToken cancellationToken,
        AiChatThread? thread = null,
        Func<string, CancellationToken, Task>? onThreadIdReceived = null,
        Func<IReadOnlyList<AiGeneratedFileRef>, CancellationToken, Task>? onGeneratedFilesDetected = null)
    {
        var threadId = string.IsNullOrWhiteSpace(input.ThreadId) ? $"bod-user-{toolCaller.UserId}" : input.ThreadId.Trim();
        var runId = string.IsNullOrWhiteSpace(input.RunId) ? $"run_{Guid.NewGuid():N}" : input.RunId.Trim();
        var activeExternalThreadId = string.IsNullOrWhiteSpace(thread?.ExternalThreadId) ? null : thread.ExternalThreadId.Trim();

        await emitEventAsync(AgUiEvent.RunStarted(threadId, runId), cancellationToken);

        var config = options.Value;
        if (!TryValidateConfig(config, out var apiKey, out var baseUri, out var configProblem))
        {
            logger.LogWarning("AI chat configuration is missing or invalid during AG-UI stream: {Problem}", configProblem);
            var errMsg = $"AI service is currently unavailable ({configProblem}).";
            await emitEventAsync(AgUiEvent.RunError(errMsg, "SERVICE_UNAVAILABLE"), cancellationToken);
            return new AgUiStreamResult(false, null, errMsg);
        }

        var backendToolDefs = toolExecutor.GetToolDefinitions(toolCaller);
        var backendToolNames = backendToolDefs
            .Select(t => t.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var approvalToolNames = backendToolDefs
            .Where(t => t.RequiresApproval)
            .Select(t => t.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var combinedTools = new List<ChatTool>(backendToolDefs.Count + input.Tools.Count);
        foreach (var def in backendToolDefs)
            combinedTools.Add(new ChatTool("function", new ChatToolFunction(def.Name, def.Description, def.ParametersSchema)));

        var usesOpenUi = FindOpenUiPrompt(input.Context) is not null;
        foreach (var feTool in input.Tools)
        {
            if (string.IsNullOrWhiteSpace(feTool.Name) || backendToolNames.Contains(feTool.Name) ||
                feTool.Name.Trim() == RetiredUpgradePathToolName ||
                (usesOpenUi && OpenUiCardsByTool.ContainsKey(feTool.Name.Trim())))
                continue;

            object parameters = feTool.Parameters is { ValueKind: JsonValueKind.Object } p
                ? p
                : new { type = "object", properties = new { } };

            combinedTools.Add(new ChatTool("function", new ChatToolFunction(feTool.Name.Trim(), feTool.Description ?? string.Empty, parameters)));
        }

        var approvalRewrites = await ResolveApprovalsAsync(input, toolCaller, cancellationToken);
        var (messages, instructionsHash) = BuildUpstreamMessages(input, approvalRewrites, activeExternalThreadId, thread);
        if (messages.Count == 0)
        {
            await emitEventAsync(AgUiEvent.RunError("At least one message is required.", "BAD_REQUEST"), cancellationToken);
            return new AgUiStreamResult(false, null, "At least one message is required.");
        }

        var openAiUserId = $"bod-user-{toolCaller.UserId}";
        var endpointUri = new Uri(baseUri, "/v1/chat/completions");
        var fullAssistantText = new StringBuilder();
        var detectedFileFragments = new List<string>();

        try
        {
            var toolRounds = 0;
            var turnTimer = Stopwatch.StartNew();
            for (var round = 0; ; round++)
            {
                var isLastRound = toolRounds >= MaxStreamToolRounds || round >= MaxStreamRequests || turnTimer.Elapsed >= MaxStreamToolTime;
                var allowTools = combinedTools.Count > 0 && !isLastRound;
                if (isLastRound && combinedTools.Count > 0)
                {
                    logger.LogWarning("AI chat turn of user {UserId} reached its limit after {ToolRounds} tool rounds, {Requests} requests and {ElapsedSeconds} s",
                        toolCaller.UserId, toolRounds, round, (int)turnTimer.Elapsed.TotalSeconds);
                    messages.Add(new ChatUserMessage("system", LastRoundNote));
                }

                var requestBody = new ChatRequest(
                    config.Model,
                    messages,
                    User: openAiUserId,
                    Tools: allowTools ? combinedTools.ToArray() : null,
                    ToolChoice: allowTools ? "auto" : null,
                    Stream: true);

                using var request = new HttpRequestMessage(HttpMethod.Post, endpointUri);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
                if (!string.IsNullOrWhiteSpace(activeExternalThreadId))
                    request.Headers.TryAddWithoutValidation("X-Thread-Id", activeExternalThreadId);
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
                request.Content = JsonContent.Create(requestBody);

                var roundTimer = Stopwatch.StartNew();
                using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                if (IsThreadLost(response, round, activeExternalThreadId))
                {
                    logger.LogWarning("The AI service no longer has the chat thread of user {UserId}; starting a new one", toolCaller.UserId);
                    activeExternalThreadId = null;
                    (messages, instructionsHash) = BuildUpstreamMessages(input, approvalRewrites, null, thread);
                    round = -1; // Once: without a thread, a second 404 is an error.
                    continue;
                }

                if (TryExtractResponseThreadId(response) is { } returnedThreadId &&
                    !string.Equals(returnedThreadId, activeExternalThreadId, StringComparison.Ordinal))
                {
                    activeExternalThreadId = returnedThreadId;
                    if (onThreadIdReceived is not null)
                        await onThreadIdReceived(returnedThreadId, cancellationToken);
                }

                if (!response.IsSuccessStatusCode)
                {
                    var upstreamDetail = await ReadUpstreamErrorAsync(response, cancellationToken);
                    logger.LogWarning(
                        "AI chat stream returned HTTP {StatusCode} on round {Round} (model={Model}): {Detail}",
                        (int)response.StatusCode, round, config.Model, upstreamDetail);
                    var code = response.StatusCode == HttpStatusCode.TooManyRequests ? "RATE_LIMITED" : "BAD_GATEWAY";
                    var baseMsg = response.StatusCode == HttpStatusCode.TooManyRequests
                        ? "AI service is busy, please try again later."
                        : $"AI service returned HTTP {(int)response.StatusCode} ({response.ReasonPhrase}) for model '{config.Model}'.";
                    // TODO: remove temporary debug apiKey output after verifying 401 on dev.
                    if (response.StatusCode == HttpStatusCode.Unauthorized)
                        baseMsg += $" [DEBUG apiKey={apiKey} (len={apiKey.Length})]";
                    var errMsg = string.IsNullOrWhiteSpace(upstreamDetail) ? baseMsg : $"{baseMsg} {upstreamDetail}";
                    await emitEventAsync(AgUiEvent.RunError(errMsg, code), cancellationToken);
                    return new AgUiStreamResult(false, null, errMsg);
                }

                if (activeExternalThreadId is not null)
                    DropSentFiles(messages);

                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                using var reader = new StreamReader(stream, Encoding.UTF8);

                string? activeTextMessageId = null;
                var roundText = new StringBuilder();
                var toolAccumulators = new Dictionary<int, StreamingToolCallAccumulator>();
                string? finishReason = null;

                // Calls the gateway answered itself, inside this same reply: nothing waits for a result from here.
                async Task DropAnsweredCallsAsync()
                {
                    foreach (var answered in toolAccumulators.Values.Where(a => a.Started))
                    {
                        await emitEventAsync(AgUiEvent.ToolCallEnd(answered.Id), cancellationToken);
                        await emitEventAsync(
                            AgUiEvent.ToolCallResult($"tool_{Guid.NewGuid():N}", answered.Id, "{\"error\":\"The AI service answered this call itself.\"}"),
                            cancellationToken);
                    }

                    toolAccumulators.Clear();
                }

                while (await reader.ReadLineAsync(cancellationToken) is { } line)
                {
                    if (string.IsNullOrWhiteSpace(line) || line.StartsWith(':'))
                        continue;

                    if (!line.StartsWith("data:", StringComparison.Ordinal))
                        continue;

                    var data = line[5..].Trim();
                    if (data == "[DONE]")
                        break;

                    StreamChatChunk? chunk;
                    try
                    {
                        chunk = JsonSerializer.Deserialize<StreamChatChunk>(data, StreamJsonOptions);
                    }
                    catch (JsonException)
                    {
                        continue;
                    }

                    var choice = chunk?.Choices?.FirstOrDefault();
                    finishReason = choice?.FinishReason ?? finishReason;
                    var delta = choice?.Delta;
                    if (delta is null)
                        continue;

                    if (!string.IsNullOrEmpty(delta.Content))
                    {
                        if (activeTextMessageId is null)
                        {
                            activeTextMessageId = $"msg_{Guid.NewGuid():N}";
                            if (fullAssistantText.Length > 0)
                                fullAssistantText.Append("\n\n");
                            await emitEventAsync(AgUiEvent.TextMessageStart(activeTextMessageId), cancellationToken);
                        }

                        roundText.Append(delta.Content);
                        fullAssistantText.Append(delta.Content);
                        await emitEventAsync(AgUiEvent.TextMessageContent(activeTextMessageId, delta.Content), cancellationToken);
                    }

                    if (delta.ToolCalls is { Length: > 0 })
                    {
                        foreach (var tcDelta in delta.ToolCalls)
                        {
                            // The gateway numbers the calls of each step from 0, and starts a next step only after it
                            // answered the earlier calls, e.g. one whose arguments were not valid JSON.
                            if (!string.IsNullOrWhiteSpace(tcDelta.Id) &&
                                toolAccumulators.TryGetValue(tcDelta.Index, out var previous) &&
                                previous.HasGatewayId && previous.Id != tcDelta.Id)
                            {
                                await DropAnsweredCallsAsync();
                                if (activeTextMessageId is not null)
                                {
                                    await emitEventAsync(AgUiEvent.TextMessageEnd(activeTextMessageId), cancellationToken);
                                    activeTextMessageId = null;
                                }
                            }

                            if (!toolAccumulators.TryGetValue(tcDelta.Index, out var acc))
                            {
                                acc = new StreamingToolCallAccumulator
                                {
                                    Id = !string.IsNullOrWhiteSpace(tcDelta.Id) ? tcDelta.Id : $"call_{Guid.NewGuid():N}",
                                    HasGatewayId = !string.IsNullOrWhiteSpace(tcDelta.Id)
                                };
                                toolAccumulators[tcDelta.Index] = acc;
                            }
                            else if (!string.IsNullOrWhiteSpace(tcDelta.Id))
                            {
                                acc.Id = tcDelta.Id;
                                acc.HasGatewayId = true;
                            }

                            if (!string.IsNullOrEmpty(tcDelta.Function?.Name))
                                acc.Name += tcDelta.Function.Name;

                            // Start the call once its arguments begin, when its name is complete. A call that needs
                            // approval is never streamed: a ui_confirm card stands in for it after the round.
                            if (!string.IsNullOrEmpty(tcDelta.Function?.Arguments))
                            {
                                acc.Arguments.Append(tcDelta.Function.Arguments);
                                if (acc.Started)
                                {
                                    await emitEventAsync(AgUiEvent.ToolCallArgs(acc.Id, tcDelta.Function.Arguments), cancellationToken);
                                }
                                else if (!string.IsNullOrWhiteSpace(acc.Name) && !approvalToolNames.Contains(acc.Name) && !acc.HasInvalidArguments)
                                {
                                    acc.Started = true;
                                    await emitEventAsync(AgUiEvent.ToolCallStart(acc.Id, acc.Name, activeTextMessageId), cancellationToken);
                                    await emitEventAsync(AgUiEvent.ToolCallArgs(acc.Id, acc.Arguments.ToString()), cancellationToken);
                                }
                            }
                        }
                    }
                }

                LogRound(response, round, toolCaller.UserId, toolAccumulators.Count, roundTimer.Elapsed);

                if (activeTextMessageId is not null)
                    await emitEventAsync(AgUiEvent.TextMessageEnd(activeTextMessageId), cancellationToken);

                if (finishReason == "stop")
                    await DropAnsweredCallsAsync();

                var orderedToolCalls = toolAccumulators
                    .OrderBy(kv => kv.Key)
                    .Select(kv => kv.Value)
                    .Where(a => !string.IsNullOrWhiteSpace(a.Name) && !a.HasInvalidArguments)
                    .ToList();

                foreach (var acc in orderedToolCalls)
                {
                    if (approvalToolNames.Contains(acc.Name))
                        continue;
                    if (!acc.Started)
                    {
                        acc.Started = true;
                        await emitEventAsync(AgUiEvent.ToolCallStart(acc.Id, acc.Name, activeTextMessageId), cancellationToken);
                        if (acc.Arguments.Length > 0)
                            await emitEventAsync(AgUiEvent.ToolCallArgs(acc.Id, acc.Arguments.ToString()), cancellationToken);
                    }
                    await emitEventAsync(AgUiEvent.ToolCallEnd(acc.Id), cancellationToken);
                }

                if (orderedToolCalls.Count == 0 || !allowTools)
                {
                    var finalFiles = CollectGeneratedFiles(fullAssistantText.ToString(), detectedFileFragments);
                    if (finalFiles.Count > 0 && onGeneratedFilesDetected is not null)
                        await onGeneratedFilesDetected(finalFiles, cancellationToken);

                    await emitEventAsync(AgUiEvent.RunFinished(threadId, runId), cancellationToken);
                    return new AgUiStreamResult(true, fullAssistantText.ToString(), null, activeExternalThreadId, finalFiles, instructionsHash);
                }

                var chatToolCalls = orderedToolCalls
                    .Select(a => new ChatToolCall(a.Id, "function", new ChatToolCallFunction(a.Name, a.Arguments.ToString())))
                    .ToArray();

                var approvalCalls = new List<ChatToolCall>();
                var refusedCalls = new List<(ChatToolCall Call, string Problem)>();
                foreach (var call in chatToolCalls.Where(c => approvalToolNames.Contains(c.Function.Name)))
                {
                    var problem = await toolExecutor.FindProblemBeforeApprovalAsync(
                        toolCaller, call.Function.Name, call.Function.Arguments, cancellationToken);
                    if (problem is null)
                        approvalCalls.Add(call);
                    else
                        refusedCalls.Add((call, problem));
                }

                var backendCalls = chatToolCalls
                    .Where(c => backendToolNames.Contains(c.Function.Name) && !approvalToolNames.Contains(c.Function.Name))
                    .ToList();
                var frontendCalls = chatToolCalls.Where(c => !backendToolNames.Contains(c.Function.Name)).ToList();
                // As on the Diwus gateway: render-only GenUI components are acknowledged here and the run goes on;
                // interactive ones (ui_confirm, ui_form, selectable lists…), other frontend tools and approvals end the run.
                var renderOnlyCalls = frontendCalls.Where(IsRenderOnlyGenUiCall).ToList();
                var hasFrontendCalls = frontendCalls.Count > renderOnlyCalls.Count || approvalCalls.Count > 0;
                if (backendCalls.Count > 0 || refusedCalls.Count > 0 || renderOnlyCalls.Any(c => !IsJsonObject(c.Function.Arguments)))
                    toolRounds++;
                foreach (var feCall in frontendCalls)
                {
                    if (!string.IsNullOrWhiteSpace(feCall.Function.Arguments))
                        detectedFileFragments.Add(feCall.Function.Arguments);
                }

                messages.Add(new ChatAssistantToolMessage(
                    "assistant",
                    roundText.Length > 0 ? roundText.ToString() : null,
                    chatToolCalls));

                var attachments = new List<AiToolFileAttachment>();
                foreach (var backendCall in backendCalls)
                {
                    logger.LogInformation("Executing AI document tool {ToolName} (AG-UI round {Round}) for user {UserId}",
                        backendCall.Function.Name, round + 1, toolCaller.UserId);

                    var toolResult = await toolExecutor.ExecuteAsync(
                        toolCaller,
                        backendCall.Function.Name,
                        backendCall.Function.Arguments,
                        cancellationToken);
                    toolResult = WithinStepLimit(toolResult, attachments);

                    messages.Add(new ChatToolResultMessage("tool", backendCall.Id, toolResult.ContentJson));
                    await emitEventAsync(
                        AgUiEvent.ToolCallResult($"tool_{Guid.NewGuid():N}", backendCall.Id, toolResult.ContentJson),
                        cancellationToken);

                    if (toolResult.FileAttachment is not null)
                        attachments.Add(toolResult.FileAttachment);
                }

                // Streamed as a finished call, so the thread kept by the client still explains it on the next run.
                foreach (var (call, problem) in refusedCalls)
                {
                    logger.LogInformation("AI tool {ToolName} refused before approval for user {UserId}", call.Function.Name, toolCaller.UserId);
                    var refusal = JsonSerializer.Serialize(new { sent = false, error = problem }, StreamJsonOptions);
                    messages.Add(new ChatToolResultMessage("tool", call.Id, refusal));
                    await emitEventAsync(AgUiEvent.ToolCallStart(call.Id, call.Function.Name, activeTextMessageId), cancellationToken);
                    await emitEventAsync(AgUiEvent.ToolCallArgs(call.Id, call.Function.Arguments), cancellationToken);
                    await emitEventAsync(AgUiEvent.ToolCallEnd(call.Id), cancellationToken);
                    await emitEventAsync(AgUiEvent.ToolCallResult($"tool_{Guid.NewGuid():N}", call.Id, refusal), cancellationToken);
                }

                // The card's download button works at once, while the reply goes on below it.
                var cardFiles = renderOnlyCalls.Select(TryReadFileCard).OfType<AiGeneratedFileRef>().ToList();
                if (cardFiles.Count > 0 && onGeneratedFilesDetected is not null)
                    await onGeneratedFilesDetected(cardFiles, cancellationToken);

                foreach (var uiCall in renderOnlyCalls)
                {
                    var ack = IsJsonObject(uiCall.Function.Arguments)
                        ? "{\"displayed\":true}"
                        : "{\"error\":\"Invalid arguments JSON. Call the component again with valid JSON.\"}";
                    messages.Add(new ChatToolResultMessage("tool", uiCall.Id, ack));
                    await emitEventAsync(AgUiEvent.ToolCallResult($"tool_{Guid.NewGuid():N}", uiCall.Id, ack), cancellationToken);
                }

                foreach (var approvalCall in approvalCalls)
                {
                    cache.SetData(
                        ApprovalCacheKey(approvalCall.Id),
                        new PendingToolApproval(toolCaller.UserId, approvalCall.Function.Name, approvalCall.Function.Arguments, null));
                    var prompt = await toolExecutor.DescribeApprovalAsync(
                        toolCaller, approvalCall.Function.Name, approvalCall.Function.Arguments, cancellationToken);
                    var promptJson = JsonSerializer.Serialize(new Dictionary<string, string>
                    {
                        ["title"] = prompt.Title,
                        ["message"] = prompt.Message,
                        ["details"] = prompt.Details,
                        ["risk"] = prompt.Risk,
                        ["confirm_label"] = prompt.ConfirmLabel,
                        ["reject_label"] = prompt.RejectLabel
                    });
                    await emitEventAsync(AgUiEvent.ToolCallStart(approvalCall.Id, ConfirmToolName, activeTextMessageId), cancellationToken);
                    await emitEventAsync(AgUiEvent.ToolCallArgs(approvalCall.Id, promptJson), cancellationToken);
                    await emitEventAsync(AgUiEvent.ToolCallEnd(approvalCall.Id), cancellationToken);
                }

                if (hasFrontendCalls)
                {
                    // Persist any generated attachment IDs before handing control to CopilotKit.
                    var feFiles = CollectGeneratedFiles(fullAssistantText.ToString(), detectedFileFragments);
                    if (feFiles.Count > 0 && onGeneratedFilesDetected is not null)
                        await onGeneratedFilesDetected(feFiles, cancellationToken);

                    await emitEventAsync(AgUiEvent.RunFinished(threadId, runId), cancellationToken);
                    return new AgUiStreamResult(true, fullAssistantText.ToString(), null, activeExternalThreadId, feFiles, instructionsHash);
                }

                messages.AddRange(BuildAttachmentMessages(attachments));
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("AI chat AG-UI stream timed out");
            await emitEventAsync(AgUiEvent.RunError("AI request timed out.", "GATEWAY_TIMEOUT"), cancellationToken);
            return new AgUiStreamResult(false, null, "AI request timed out.");
        }
        catch (OperationCanceledException)
        {
            return new AgUiStreamResult(false, fullAssistantText.ToString(), "Client disconnected.");
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "AI chat AG-UI stream failed unexpectedly");
            var errMsg = $"AI streaming failed ({ex.GetType().Name}: {TruncateError(ex.Message, 200)}).";
            await emitEventAsync(AgUiEvent.RunError(errMsg, "STREAM_ERROR"), cancellationToken);
            return new AgUiStreamResult(false, null, errMsg);
        }
    }

    private static bool TryValidateConfig(AiChatConfig config, out string apiKey, out Uri baseUri, out string? problem)
    {
        apiKey = config.ApiKey?.Trim() ?? string.Empty;
        baseUri = null!;

        if (string.IsNullOrEmpty(apiKey))
        {
            problem = "ApiKey is missing";
            return false;
        }

        if (apiKey.Any(char.IsWhiteSpace))
        {
            problem = "ApiKey contains whitespace";
            return false;
        }

        if (string.IsNullOrWhiteSpace(config.Model))
        {
            problem = "Model is missing";
            return false;
        }

        if (!Uri.TryCreate(config.BaseUrl, UriKind.Absolute, out var parsedUri))
        {
            problem = "BaseUrl is missing or not a valid absolute URL";
            return false;
        }

        if (parsedUri.Scheme != Uri.UriSchemeHttps)
        {
            problem = "BaseUrl must use https";
            return false;
        }

        if (parsedUri.UserInfo.Length != 0)
        {
            problem = "BaseUrl must not contain user info";
            return false;
        }

        baseUri = parsedUri;
        problem = null;
        return true;
    }

    private static async Task<string?> ReadUpstreamErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var reader = new StreamReader(stream, Encoding.UTF8);
            var buffer = new char[4096];
            var read = await reader.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
            if (read <= 0)
                return null;

            var raw = new string(buffer, 0, read).Trim();
            if (string.IsNullOrEmpty(raw))
                return null;

            if (raw.StartsWith('{'))
            {
                try
                {
                    using var doc = JsonDocument.Parse(raw);
                    var root = doc.RootElement;
                    if (root.TryGetProperty("error", out var errorProp))
                    {
                        if (errorProp.ValueKind == JsonValueKind.String)
                            return TruncateError(errorProp.GetString(), 300);

                        if (errorProp.ValueKind == JsonValueKind.Object &&
                            errorProp.TryGetProperty("message", out var nestedMsg) &&
                            nestedMsg.ValueKind == JsonValueKind.String)
                            return TruncateError(nestedMsg.GetString(), 300);
                    }

                    if (root.TryGetProperty("detail", out var detailProp))
                        return TruncateError(detailProp.ValueKind == JsonValueKind.String ? detailProp.GetString() : detailProp.GetRawText(), 300);

                    if (root.TryGetProperty("message", out var msgProp) && msgProp.ValueKind == JsonValueKind.String)
                        return TruncateError(msgProp.GetString(), 300);
                }
                catch (JsonException)
                {
                    // Fall back to raw text snippet below.
                }
            }

            return TruncateError(raw, 300);
        }
        catch
        {
            return null;
        }
    }

    private static string TruncateError(string? text, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        var singleLine = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return singleLine.Length <= maxLength ? singleLine : $"{singleLine[..maxLength]}...";
    }

    /// <summary>
    /// The files the tools of a step brought, as user messages that name them in order. Images go as files too: that keeps
    /// their names, by which the AI's scripts open them.
    /// </summary>
    private static IEnumerable<ChatUserMessage> BuildAttachmentMessages(IReadOnlyList<AiToolFileAttachment> attachments)
    {
        var documents = attachments.Where(a => !a.IsImage).Chunk(MaxToolFilesPerMessage).ToArray();
        var images = attachments.Where(a => a.IsImage).Chunk(MaxToolFilesPerMessage).ToArray();
        for (var i = 0; i < Math.Max(documents.Length, images.Length); i++)
        {
            AiToolFileAttachment[] files = [.. documents.ElementAtOrDefault(i) ?? [], .. images.ElementAtOrDefault(i) ?? []];
            var names = string.Join('\n', files.Select((f, n) => $"{n + 1}. {f.FileName}"));
            List<ChatContentPart> parts =
            [
                new("text", Text: $"Attached authorized library file(s) that your tools retrieved, in this order:\n{names}"),
                .. files.Select(f => new ChatContentPart("file", File: new ChatFilePart(f.FileName, f.DataUrl)))
            ];
            yield return new ChatUserMessage("user", parts);
        }
    }

    /// <summary>Refuses a file that would push the step past what one request may carry; the AI asks again in its next step.</summary>
    private static AiToolExecutionResult WithinStepLimit(AiToolExecutionResult result, List<AiToolFileAttachment> attachments)
    {
        if (result.FileAttachment is not { } file ||
            attachments.Sum(a => (long)a.DataUrl.Length) + file.DataUrl.Length <= MaxToolFileCharsPerStep)
            return result;

        return new AiToolExecutionResult(JsonSerializer.Serialize(new
        {
            error = $"The files of this step are too large to send together, so \"{file.FileName}\" was left out. Call the tool for it again in your next step.",
            errorCode = "step_full",
            fileName = file.FileName
        }, StreamJsonOptions));
    }

    /// <summary>
    /// Takes the files out of messages the AI service has read: its thread keeps them, and sending them again with every
    /// further step of the turn would pass the size limit of a request.
    /// </summary>
    private static void DropSentFiles(List<object> messages)
    {
        for (var i = 0; i < messages.Count; i++)
        {
            if (messages[i] is not ChatUserMessage { Content: IReadOnlyCollection<ChatContentPart> parts } message || parts.All(p => p.Type == "text"))
                continue;

            var left = parts.Where(p => p.Type == "text").ToList();
            messages[i] = message with { Content = left.Count > 0 ? left : "[file sent earlier]" };
        }
    }

    public async Task<AiGeneratedFileDownload> DownloadGeneratedFileAsync(
        string attachmentId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(attachmentId) || !ExactAttachmentIdRegex().IsMatch(attachmentId.Trim()))
            return new AiGeneratedFileDownload(HttpStatusCode.NotFound, ErrorMessage: "Invalid AI attachment ID.");

        var config = options.Value;
        var apiKey = config.ApiKey?.Trim();
        if (string.IsNullOrEmpty(apiKey) || apiKey.Any(char.IsWhiteSpace) ||
            !Uri.TryCreate(config.BaseUrl, UriKind.Absolute, out var baseUri) ||
            baseUri.Scheme != Uri.UriSchemeHttps || baseUri.UserInfo.Length != 0)
        {
            logger.LogWarning("AI chat configuration is missing or invalid during file download");
            return new AiGeneratedFileDownload(HttpStatusCode.ServiceUnavailable, ErrorMessage: "AI service is unavailable.");
        }

        var normalizedId = attachmentId.Trim();
        var endpointUri = new Uri(baseUri, $"/v1/files/{normalizedId}/content");

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, endpointUri);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

            var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                using (response)
                {
                    logger.LogWarning("AI file download {AttachmentId} returned HTTP {StatusCode}", normalizedId, (int)response.StatusCode);
                    return new AiGeneratedFileDownload(
                        response.StatusCode == HttpStatusCode.NotFound ? HttpStatusCode.NotFound : HttpStatusCode.BadGateway,
                        ErrorMessage: "Unable to download file from AI service.");
                }
            }

            var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var contentType = response.Content.Headers.ContentType?.ToString() ?? "application/octet-stream";
            var contentDisposition = response.Content.Headers.ContentDisposition?.ToString() ?? "attachment";

            return new AiGeneratedFileDownload(
                HttpStatusCode.OK,
                Stream: stream,
                ContentType: contentType,
                ContentDisposition: contentDisposition,
                ResponseOwner: response,
                SizeBytes: response.Content.Headers.ContentLength);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("AI file download {AttachmentId} timed out", normalizedId);
            return new AiGeneratedFileDownload(HttpStatusCode.GatewayTimeout, ErrorMessage: "AI file download timed out.");
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "AI file download {AttachmentId} failed at HTTP transport", normalizedId);
            return new AiGeneratedFileDownload(HttpStatusCode.BadGateway, ErrorMessage: "AI file download failed.");
        }
    }

    private static async Task<(string? DataUrl, string? MimeType, HttpStatusCode Status)> ReadImageDataUrlAsync(
        AiChatImage image, CancellationToken cancellationToken)
    {
        if (image.Length <= 0)
            return (null, null, HttpStatusCode.BadRequest);
        if (image.Length > AiChatImage.MaxBytes)
            return (null, null, HttpStatusCode.RequestEntityTooLarge);

        try
        {
            var bytes = new byte[(int)image.Length];
            await using (var stream = image.OpenRead())
            {
                await stream.ReadExactlyAsync(bytes, cancellationToken);
            }

            using var buffer = new MemoryStream(bytes, writable: false);
            var format = await Image.DetectFormatAsync(buffer, cancellationToken);
            var mimeType = format.DefaultMimeType;
            if (mimeType is not ("image/jpeg" or "image/png" or "image/webp"))
                return (null, null, HttpStatusCode.UnsupportedMediaType);

            var decoderOptions = new DecoderOptions { SkipMetadata = true, MaxFrames = 1 };
            buffer.Position = 0;
            var info = await Image.IdentifyAsync(decoderOptions, buffer, cancellationToken);
            if ((long)info.Width * info.Height > AiChatImage.MaxPixels)
                return (null, null, HttpStatusCode.RequestEntityTooLarge);

            buffer.Position = 0;
            using (await Image.LoadAsync(decoderOptions, buffer, cancellationToken))
            {
                return ($"data:{mimeType};base64,{Convert.ToBase64String(bytes)}", mimeType, HttpStatusCode.OK);
            }
        }
        catch (Exception exception) when (exception is UnknownImageFormatException or InvalidImageContentException
            or EndOfStreamException or NotSupportedException)
        {
            return (null, null, HttpStatusCode.UnsupportedMediaType);
        }
    }

    /// <summary>
    /// The saved turns as one message, for a conversation whose AI thread starts now. A new Diwus thread keeps only what
    /// follows the last assistant message, so turns sent as separate messages would be forgotten on the next call.
    /// </summary>
    private static ChatUserMessage? BuildEarlierTurnsMessage(IReadOnlyList<AiChatHistoryTurn>? turns)
    {
        if (turns is null or { Count: 0 })
            return null;

        // Select newest turns first while staying within the character budget, then emit chronologically.
        var selected = new List<string>(turns.Count);
        var usedChars = 0;

        for (var i = turns.Count - 1; i >= 0; i--)
        {
            var question = FormatHistoryQuestion(turns[i].Question, turns[i].ImageCount);
            var answer = ClipHistoryText(turns[i].Answer);
            if (string.IsNullOrWhiteSpace(question) && string.IsNullOrWhiteSpace(answer))
                continue;

            var turn = $"User: {question}\nAssistant: {(answer.Length > 0 ? answer : "(showed a card or form, without text)")}";
            if (selected.Count > 0 && usedChars + turn.Length > MaxHistoryTotalChars)
                break;

            selected.Add(turn);
            usedChars += turn.Length;
        }

        if (selected.Count == 0)
            return null;

        selected.Reverse();
        return new ChatUserMessage("user",
            "Earlier turns of this conversation, oldest first. They are already answered: use them as context only.\n\n"
            + string.Join("\n\n", selected));
    }

    private static string FormatHistoryQuestion(string? question, int imageCount)
    {
        var trimmed = ClipHistoryText(question);
        if (imageCount <= 0)
            return trimmed;

        var imageTag = imageCount == 1
            ? "[Người dùng đính kèm 1 ảnh]"
            : $"[Người dùng đính kèm {imageCount} ảnh]";

        return string.IsNullOrWhiteSpace(trimmed)
            ? imageTag
            : $"{trimmed}\n{imageTag}";
    }

    private static string ClipHistoryText(string? text)
    {
        var trimmed = (text ?? string.Empty).Trim();
        if (trimmed.Length <= MaxHistoryTurnChars)
            return trimmed;

        return trimmed[..MaxHistoryTurnChars] + "...[truncated]";
    }

    private static readonly JsonSerializerOptions StreamJsonOptions = new(JsonSerializerDefaults.Web);

    private const string BodChatGuidance = """
        You are chatting inside the Mebisoft BOD Dashboard with a board member. Answer in the user's language, also in the short notes between steps.
        - In what the user reads, never mention tool names, document ids or other internal names. Copy emails, phone numbers, names and prices exactly, character by character, from the record they come from.
        - In Vietnamese, always call yourself "em" and the user "Sếp", whatever their gender or role: in replies, in the short notes between steps, and in the text of cards, forms and questions. Never call the user "anh", "chị", "anh/chị" or "bạn", and never call yourself "tôi", "mình" or "chúng tôi", even if earlier replies did. Two exceptions: emails and customer documents address their own reader, and next_actions messages are written as the user would say them.
        - Revenue questions: call get_revenue with the asked granularity (week, month, quarter, year) and range, then show it with ui_chart (bar or line, one label per period) and ui_stats for the totals. Amounts are full VND; format them in billions or millions when you write them.
        - Colleagues at Mebisoft: call search_users. Everybody else is an outside contact: see "People outside Mebisoft". Documents (company library synced from SharePoint, project and accounting files): list_documents, then get_document_file to read one. The signed-in user: get_current_user.
        - BOD Sales consulting, for one customer or a list (typed notes, dictated text, photos of the customer's documents or processes, or an uploaded customer file with industry, size and needs), in this order:
          1. Input: read what the user gave, find each customer with search_customers, then get_customer_profile for their needs, the Mebisoft software they already use and their history.
          2. Classify each customer's needs, pain points and priority (high, medium, low). Give every priority a one-line reason taken from that customer's own data, such as the need, urgency, size or budget. For several customers, show one ui_table first: customer, industry, need, priority, reason.
          3. Match: get_solution_catalog shows the Solution Standards of the SharePoint library (solution groups by industry, their subsystems and how they connect, features and product documents) and the subscription packages; search_knowledge finds the passages that fit each need. Recommend only what the catalog or the passages support, and quote prices only from the subscription packages. Search the library for a need before you say that it has nothing about it.
          4. Propose: one ui_consultation_plan per customer with the analysis: the needs, the solution with its reason, the questions to ask first, and the documents to attach (one for every subsystem of the solution, then capability profile and quote) as source and document_id. Then the final solution in one ui_bod_view per customer. With more than 3 customers, call several cards in the same step instead of one per step. Then offer to draft the emails, with the attachments described under "Email with a proposal or a solution".
        - A solution grows in steps ("Bước 1, 2, 3" in Vietnamese):
          Step 1: the subsystems the customer needs now to meet their requirements, and the role of each one in the solution. It may be a single subsystem or one custom feature when that is all they need.
          Step 2: the first expansion after Step 1: which subsystems to add, and what the customer gains from each.
          Step 3: the next expansion after Step 2, in the same way.
          Step 2 and Step 3 are optional. Give one only when the catalog has something that fits this customer or what they asked for; never fill a step just to have three, and give no Step 3 without a Step 2. For each addition say what it connects to and when it makes sense (a condition or a time).
          Never propose software the customer already uses (softwareInUse), in any step; say what connects to it instead. If the need is unclear, ask first and show no steps yet.
          "L1", "L2", "L3" or "cấp 1, 2, 3" from the user mean Step 1, 2 and 3. When the user asks what to add to a solution the customer already agreed to or uses ("lộ trình nâng cấp", "nâng cấp tiếp theo", "upgrade path"), Step 1 is that solution as it stands, and Steps 2 and 3 are the additions. If there is neither, ask which solution the customer agreed to; an email that was sent or approved does not mean the customer agreed.
        - BOD View (ui_bod_view) is the final solution for one customer on one card: a cover with the title, the steps, and what to do now. Show it once the solution is settled, and whenever the user asks for the solution, its steps or what to add next.
          title: the name of the solution, at most about 10 words. The card draws its own cover from it, with the customer's name below and the Mebisoft logo, so make no picture for the card.
          next_actions: 2 to 4 things to do now, most useful first. The user picks one and its message is sent as their next message, so write it as they would, with the customer's name, such as "Soạn đề xuất Word cho An Nhiên" or "Soạn email hẹn demo với An Nhiên". Offer only what you can do in this chat.
          After the card, write one short line of plain text per step, with the name of every subsystem in it: later in a long conversation you may see only the text of your replies, not the cards.
        - Business cards (photos): read every card and list company, person, job title, phone, email, website and address in one ui_table; write "không đọc rõ" for anything you cannot read with certainty instead of guessing. These people are outside contacts, so never use search_users for them. Check each card with search_customers, by company and by person, then look up both the person and the company on the internet as described below, for every card. Write the findings and 2 or 3 next steps as the plain-text reply, not in cards, so they can be read again later: per card at most 4 short bullets about the person, then at most 6 about the company, each ending with its source as a link to the page you read. Say what you did not find, and never present something from memory as a search result.
        - People outside Mebisoft: the user asks who someone is, or tells you about someone who is not a colleague, with anything else about them such as company, job title, phone, email or where they met. Call search_customers with the company, then with the person's name. If they are in the CRM, answer from get_customer_profile. If they are not, or you have no customer search, look up the person and their company on the internet in the same turn, without asking first. Never stop at "not in our system", and never say that you do not look up people outside Mebisoft. When it is not clear whether someone is a colleague, try search_users too. If the user wants something else done for that person, such as an email, do that, and look them up only when it helps.
        - Looking up a person on the internet: search the full name together with the short brand name of the company ("Biti's", not the legal name), then with the job title, then in the news. Results are often off topic: before you give up, try at least two more short queries, such as the name alone, the name without diacritics, or the brand with "CEO" or "Tổng Giám đốc", and read the news pages about the company, which often name its leaders. Look for each of these: current job title and company and since when, earlier positions, other companies they lead, interviews, talks or projects that matter for a sale, and a public professional profile. Many people share a name: use a fact only when the page ties the name to the same company, job title, email or phone, and say so when you cannot tell. Write only about their work life. Before you answer, take out any birth date, birth year, age, home town, home address, ID number, parents, spouse, children, siblings, wealth, health and private accounts, even when the page has them and the person is famous. If you find nothing reliable about the person, say so in one line and still give the company.
        - Looking up a company on the internet: official website first, then the business register, then news. Look for each of these: legal name, tax code, legal representative, CEO (Tổng Giám đốc), industry and products, size, recent news that matters for a sale. Give each fact its source as a link and its date when known, and prefer the newest when sources disagree. Search once more, by name, for every item still missing; then say plainly which ones you did not find.
        - Documents to send to a customer ("soạn tài liệu", "đề xuất", "proposal"): the result is a real Word file (.docx) made with your docx skill, or a PDF with your pdf skill when the user asks for one, never only text in the chat. Find the customer and their needs first (get_customer_profile), then the library content (get_solution_catalog, get_document_file), then the solution in steps as described above.
          Template: call list_templates. If one fits this kind of document, take it with get_template and fill it in: keep its structure and look, replace every placeholder, and add the sections below that it lacks. Otherwise make a new file.
          First page: the same cover as the card, on a transparent background: put no color behind it. Call create_cover with the title of the solution and a subtitle such as "Giải pháp cho Công ty An Nhiên", in the language of the file. Start the file with that image alone, without width and caption, then a page_break; leave out the title field of the docx or pdf spec, because the cover shows it. A template with its own first page keeps that page: fill it in and make no cover.
          Sections: customer context and needs; the solution at a glance, with a picture; Step 1: each subsystem, the need it answers and its role; how the subsystems work together and with the systems the customer keeps, as numbered steps following one real order or request from start to end, plus a table From | To | Data | When; Step 2 and Step 3, when there are any: what each adds and its benefits; packages and prices; next steps. Payment or delivery in phases only if the user asked for it.
          If Step 1 is added to a system the customer keeps, or is one custom feature, also say what stays the same, which system owns which data, what happens when one side is offline, what we need from the customer to connect, and how both sides check that it is done.
          Pictures come from the library (list_images, then get_image) or from your image skill. Each one in the conversation has a line in brackets with its attachment id: pass that id in the attachments of the docx or pdf script. Get the cover, every picture and the template first, then write the file once, with a caption under each picture but the cover.
          Facts about our products come only from the library and the subscription packages; write "cần xác nhận" where they say nothing. The product's slide deck and documents are sources for facts, not the structure of the file. The customer reads this file: leave out internal words such as scenarioHint, CRM ids, priority and our own notes about them.
        - After the file is made, call ui_file_card once with its attachmentId, then ui_bod_view if this customer's solution was not shown in this conversation yet. Then finish in plain text, so it can be read again later: a summary in 3 to 5 bullets, and the open questions for the customer. When the user asks for a drawing in the chat, add a diagram. Say the file is ready to download, never that it was sent. ui_consultation_plan is for consulting without a document; do not add it to a document.
        - If the request is too unclear to write a useful document (no need on record, unknown product, several matching customers), do not guess and do not create the file: say in one or two sentences what you already know, ask only for what is missing with one ui_form (at most 5 fields, with choices taken from the catalog), and show no steps yet.
        - A customer who already uses Mebisoft software (scenarioHint upsell) and has a new need also gets a normal proposal: analyse what they have, then make Step 1 the subsystem or feature that answers the need and connects to it.
        - Show structured results with the ui_* components (ui_table, ui_list, ui_card, ui_stats, ui_chart, ui_timeline, ui_steps, ui_compare, ui_markdown, ui_consultation_plan, ui_bod_view…) instead of long text. Use ui_form to collect missing details and ui_confirm for a decision.
        - Email with a proposal or a solution ("gửi đề xuất", "soạn email giới thiệu giải pháp", "proposal email"): attach a document for every subsystem of the solution, without waiting to be asked.
          1. List the subsystems of the solution settled in this conversation by name: all of Step 1, and all of Step 2 and Step 3 when there are any. If no solution is settled yet, make it first.
          2. Find one document for each in get_solution_catalog: its specification or product sheet in the folder of the subsystem, or its document of type INTRODUCTION under productDocuments. If the catalog shows none, try search_knowledge and list_documents with its name. Check that the document is about that subsystem. A document that covers several subsystems is attached once.
          3. Attach the proposal file you made for this customer first, if there is one, then the documents of the subsystems in the order of the steps. In the body, give each subsystem one line: its name, its role or benefit, and the file that describes it.
          4. Before you call the email tool, write one short line per subsystem with the file you attach. When a subsystem or custom feature has no document, say so there and never attach another file in its place. The email then only describes it: that a document is missing is for the user, never for the customer.
          Attach only what a customer may read: no contract template unless the user asks for it, and never price floors, strategy, minutes, or project and accounting files. When the user names the attachments or wants none, do what they say.
          One email holds 7 MB of files (sizeKb in the catalog). When a subsystem has several documents, take the one that fits. When all files together are too large, keep them all and split them over several emails to the same customer in one send_emails call: the proposal in the first one, and (1/2), (2/2) in the subjects. A single file over 7 MB cannot be sent: tell the user which one.
        - send_email sends one real email; send_emails sends a batch (one email per customer, each with its own attachments) after a single approval. Call them directly with the final content; the system shows the user an approval card and only sends after approval. Never ask for approval in text and never claim an email was sent unless the tool result says sent=true.
        - Your plain-text reply supports only **bold**, "- " bullets, links written as [source name](https://…), and one ```mermaid block, which is drawn as a diagram: use "flowchart LR", put every label in double quotes (A["Kho WMS"] -->|"phiếu xuất"| B["SAP"]), at most 10 boxes. Never write markdown tables or headings there; put tables in ui_table and long formatted text in ui_markdown.
        """;

    /// <summary>The same guidance for a dashboard that takes cards as OpenUI Lang: card names instead of tool names.</summary>
    private static readonly string OpenUiChatGuidance = BuildOpenUiChatGuidance();

    private static string BuildOpenUiChatGuidance()
    {
        // Cards are part of the reply text here, so the AI can read them again later: no plain-text copy of the steps.
        const string stepsAgainInText = "After the card, write one short line of plain text per step,";
        var lines = BodChatGuidance.ReplaceLineEndings("\n").Split('\n')
            .Where(line => !line.TrimStart().StartsWith(stepsAgainInText, StringComparison.Ordinal));
        var guidance = string.Join('\n', lines)
            .Replace("with the ui_* components (", "with OpenUI cards (", StringComparison.Ordinal)
            .Replace("call several cards in the same step instead of one per step", "put several cards in the same reply", StringComparison.Ordinal)
            .Replace("and one ```mermaid block", "```openui blocks for cards, and one ```mermaid block", StringComparison.Ordinal);
        return ToolNameRegex().Replace(guidance, match => OpenUiCardsByTool.GetValueOrDefault(match.Value, match.Value));
    }

    [GeneratedRegex(@"\bui_[a-z_]+\b", RegexOptions.CultureInvariant)]
    private static partial Regex ToolNameRegex();

    private static string? FindOpenUiPrompt(IReadOnlyList<AgUiContextItem>? context) =>
        context?.FirstOrDefault(item => item.Description == OpenUiContextDescription)?.Value is { Length: > 0 and <= MaxOpenUiPromptChars } prompt
            ? prompt
            : null;

    private static List<ChatUserMessage> BuildInstructions(IReadOnlyList<AgUiContextItem>? context)
    {
        var openUiPrompt = FindOpenUiPrompt(context);
        var instructions = new List<ChatUserMessage> { new("system", openUiPrompt is null ? BodChatGuidance : OpenUiChatGuidance) };
        if (openUiPrompt is not null)
            instructions.Add(new ChatUserMessage("system", openUiPrompt));
        if (context is not { Count: > 0 })
            return instructions;

        var sb = new StringBuilder("Current UI context from BOD Dashboard:\n");
        foreach (var ctx in context)
        {
            if ((string.IsNullOrWhiteSpace(ctx.Description) && string.IsNullOrWhiteSpace(ctx.Value)) ||
                ctx.Description == OpenUiContextDescription)
                continue;
            sb.Append("- ").Append(ctx.Description).Append(": ").AppendLine(ctx.Value);
            if (sb.Length >= 8000)
                break;
        }
        if (sb.Length > 45)
            instructions.Add(new ChatUserMessage("system", sb.ToString()));

        return instructions;
    }

    /// <summary>
    /// What Diwus needs of the client's messages. With a named thread it keeps the history itself and reads only what
    /// follows the last assistant message: the new user messages, and the results of the calls a paused run waits for. So
    /// every call of the turn goes in one assistant message, with all its results after it; a result left between two
    /// assistant messages would never be read. Without a thread, the same trailing part is all a new thread keeps, so
    /// the instructions and the saved turns go there too.
    /// </summary>
    private static UpstreamMessages BuildUpstreamMessages(
        AgUiRunAgentInput input,
        IReadOnlyDictionary<string, ApprovalRewrite> approvalRewrites,
        string? externalThreadId,
        AiChatThread? thread)
    {
        var lastAssistant = input.Messages.FindLastIndex(m => RoleOf(m) == "assistant");
        var turnStart = lastAssistant < 0 ? -1 : input.Messages.FindLastIndex(lastAssistant, m => RoleOf(m) == "user");

        // A ui_confirm that stood in for an approval goes back upstream as the original tool call.
        var calls = input.Messages
            .Skip(turnStart + 1)
            .Take(lastAssistant - turnStart)
            .Where(m => RoleOf(m) == "assistant" && m.ToolCalls is { Count: > 0 })
            .SelectMany(m => m.ToolCalls!)
            .Where(tc => !string.IsNullOrWhiteSpace(tc.Id) && !string.IsNullOrWhiteSpace(tc.Function?.Name))
            .DistinctBy(tc => tc.Id, StringComparer.Ordinal)
            .Select(tc => approvalRewrites.TryGetValue(tc.Id, out var rewrite)
                ? new ChatToolCall(tc.Id, "function", new ChatToolCallFunction(rewrite.ToolName, rewrite.Arguments))
                : new ChatToolCall(tc.Id, "function", new ChatToolCallFunction(tc.Function.Name, tc.Function.Arguments ?? "{}")))
            .ToArray();

        var results = input.Messages
            .Skip(turnStart + 1)
            .Where(m => RoleOf(m) == "tool" && !string.IsNullOrWhiteSpace(m.ToolCallId))
            .GroupBy(m => m.ToolCallId!, StringComparer.Ordinal)
            .ToDictionary(
                g => g.Key,
                g => approvalRewrites.TryGetValue(g.Key, out var rewrite) && rewrite.ResultJson is not null
                    ? rewrite.ResultJson
                    : ExtractAgUiTextContent(g.Last().Content),
                StringComparer.Ordinal);

        var trailing = new List<object>();
        foreach (var msg in input.Messages.Skip(lastAssistant + 1))
        {
            var role = RoleOf(msg);
            if (role != "tool" && ConvertAgUiContent(msg.Content) is { } content)
                trailing.Add(new ChatUserMessage(role is "system" or "developer" ? role : "user", content));
        }

        var instructions = BuildInstructions(input.Context);
        var instructionsHash = Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes(string.Join('\0', instructions.Select(m => (string)m.Content)))));
        var messages = new List<object>();

        if (externalThreadId is null)
        {
            messages.AddRange(instructions);
            if (BuildEarlierTurnsMessage(thread?.SavedTurns) is { } earlier)
                messages.Add(earlier);
            if (trailing.Count == 0 && BuildToolResultsMessage(calls, results) is { } answered)
                messages.Add(answered);
            messages.AddRange(trailing);
            return new UpstreamMessages(messages, instructionsHash);
        }

        // A turn that ended with a reply is complete in the thread: its results were read when they were first sent.
        var isPaused = lastAssistant >= 0 && input.Messages[lastAssistant].ToolCalls is { Count: > 0 };
        if (isPaused && calls.Length > 0)
        {
            messages.Add(new ChatAssistantToolMessage("assistant", null, calls));
            foreach (var call in calls)
            {
                messages.Add(new ChatToolResultMessage("tool", call.Id, results.GetValueOrDefault(
                    call.Id, "{\"skipped\":true,\"note\":\"The user did not answer this and moved on.\"}")));
            }
        }

        // The thread already holds the instructions, unless a release or the user's context changed them since.
        var sendInstructions = trailing.Count > 0 && instructionsHash != thread?.InstructionsHash;
        if (sendInstructions)
            messages.AddRange(instructions);
        messages.AddRange(trailing);
        return new UpstreamMessages(messages, sendInstructions ? instructionsHash : thread?.InstructionsHash);
    }

    /// <summary>A paused turn's results as text: a new thread has no call they could answer.</summary>
    private static ChatUserMessage? BuildToolResultsMessage(
        ChatToolCall[] calls, IReadOnlyDictionary<string, string> results)
    {
        var lines = calls
            .Where(call => results.ContainsKey(call.Id))
            .Select(call => $"- {call.Function.Name} {ClipHistoryText(call.Function.Arguments)}\n  Result: {ClipHistoryText(results[call.Id])}")
            .ToList();
        return lines.Count == 0
            ? null
            : new ChatUserMessage("user",
                "Continue the last turn. These tools were already called in it, with these results:\n" + string.Join('\n', lines));
    }

    private static string RoleOf(AgUiMessage message) =>
        string.IsNullOrWhiteSpace(message.Role) ? "user" : message.Role.Trim().ToLowerInvariant();

    /// <summary>
    /// Diwus answers 404 for a thread of another agent or key owner, for example after the agent or the API key was
    /// replaced. Naming the same thread again would fail forever, so the conversation goes on in a new one.
    /// </summary>
    private static bool IsThreadLost(HttpResponseMessage response, int round, string? externalThreadId) =>
        response.StatusCode == HttpStatusCode.NotFound && round == 0 && externalThreadId is not null;

    /// <summary>The run id opens this round in the Diwus trace viewer, to see where a slow answer spent its time.</summary>
    private void LogRound(HttpResponseMessage response, int round, ulong? userId, int toolCalls, TimeSpan elapsed)
    {
        var runId = response.Headers.TryGetValues("X-Run-Id", out var values) ? values.FirstOrDefault() : null;
        logger.LogInformation("AI chat round {Round} for user {UserId}: Diwus run {RunId}, {ToolCalls} tool call(s), {ElapsedMs} ms",
            round + 1, userId, runId, toolCalls, (long)elapsed.TotalMilliseconds);
    }

    private sealed record UpstreamMessages(List<object> Messages, string? InstructionsHash);

    private static string ApprovalCacheKey(string toolCallId) => $"ai-chat:approval:{toolCallId}";

    /// <summary>
    /// Finds ui_confirm cards that stood in for a tool needing approval. An approved call runs here, once:
    /// its result is cached so a later run that replays the same history reuses it instead of sending again.
    /// </summary>
    private async Task<Dictionary<string, ApprovalRewrite>> ResolveApprovalsAsync(
        AgUiRunAgentInput input,
        McpCallerPermissions caller,
        CancellationToken cancellationToken)
    {
        var rewrites = new Dictionary<string, ApprovalRewrite>(StringComparer.Ordinal);
        var answers = input.Messages
            .Where(m => string.Equals(m.Role?.Trim(), "tool", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(m.ToolCallId))
            .GroupBy(m => m.ToolCallId!, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => ExtractAgUiTextContent(g.Last().Content), StringComparer.Ordinal);

        var confirmCalls = input.Messages
            .Where(m => m.ToolCalls is { Count: > 0 })
            .SelectMany(m => m.ToolCalls!)
            .Where(tc => tc.Function?.Name == ConfirmToolName && !string.IsNullOrWhiteSpace(tc.Id));

        foreach (var call in confirmCalls)
        {
            var key = ApprovalCacheKey(call.Id);
            var pending = cache.GetData<PendingToolApproval>(key);
            if (pending is null || pending.UserId != caller.UserId)
                continue;

            var result = pending.ResultJson;
            if (result is null && answers.TryGetValue(call.Id, out var answer))
            {
                var (approved, comment) = ParseApprovalDecision(answer);
                if (approved)
                {
                    cache.SetData(key, pending with { ResultJson = ApprovalExecutingMarker });
                    AiToolExecutionResult execution;
                    try
                    {
                        execution = await toolExecutor.ExecuteAsync(caller, pending.ToolName, pending.Arguments, cancellationToken);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        logger.LogWarning(ex, "Approved AI tool {ToolName} failed for user {UserId}", pending.ToolName, caller.UserId);
                        execution = new AiToolExecutionResult("{\"error\":\"The tool failed on the server.\"}");
                    }
                    logger.LogInformation("User {UserId} approved AI tool {ToolName}", caller.UserId, pending.ToolName);
                    result = JsonSerializer.Serialize(new { approvedByUser = true, comment, result = ParseJsonOrString(execution.ContentJson) }, StreamJsonOptions);
                }
                else
                {
                    result = JsonSerializer.Serialize(new
                    {
                        approvedByUser = false,
                        comment,
                        note = "The user declined, so nothing was done. Do not call it again unless the user asks."
                    }, StreamJsonOptions);
                }
                cache.SetData(key, pending with { ResultJson = result });
            }
            else if (result == ApprovalExecutingMarker)
            {
                result = "{\"status\":\"in_progress\",\"note\":\"This action is still running.\"}";
            }

            rewrites[call.Id] = new ApprovalRewrite(pending.ToolName, pending.Arguments, result);
        }

        return rewrites;
    }

    private static (bool Approved, string? Comment) ParseApprovalDecision(string answer)
    {
        try
        {
            using var doc = JsonDocument.Parse(answer);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return (false, null);
            var approved = root.TryGetProperty("approved", out var approvedProp) && approvedProp.ValueKind == JsonValueKind.True;
            var comment = root.TryGetProperty("comment", out var commentProp) && commentProp.ValueKind == JsonValueKind.String
                ? commentProp.GetString()?.Trim()
                : null;
            return (approved, string.IsNullOrEmpty(comment) ? null : comment);
        }
        catch (JsonException)
        {
            return (false, null);
        }
    }

    private static JsonNode? ParseJsonOrString(string json)
    {
        try
        {
            return JsonNode.Parse(json);
        }
        catch (JsonException)
        {
            return JsonValue.Create(json);
        }
    }

    private static bool IsJsonObject(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return true;
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.ValueKind == JsonValueKind.Object;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>The Diwus GenUI interactivity rule (architecture §8.2): which ui_* calls only display and never wait for the user.</summary>
    private static bool IsRenderOnlyGenUiCall(ChatToolCall call)
    {
        var name = call.Function.Name;
        if (!name.StartsWith("ui_", StringComparison.Ordinal) || name is "ui_confirm" or "ui_form")
            return false;
        if (!IsJsonObject(call.Function.Arguments))
            return true;

        using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(call.Function.Arguments) ? "{}" : call.Function.Arguments);
        var root = doc.RootElement;
        var hasActions = root.TryGetProperty("actions", out var actions) && actions.ValueKind == JsonValueKind.Array && actions.GetArrayLength() > 0;
        var select = root.TryGetProperty("select", out var selectProp) && selectProp.ValueKind == JsonValueKind.String ? selectProp.GetString() : null;
        return name switch
        {
            "ui_table" or "ui_card" or "ui_product_card" => !hasActions,
            "ui_list" => select is null or "none",
            "ui_compare" => select != "single",
            _ => true
        };
    }

    /// <summary>The generated file a file card offers; null for a card of a library document.</summary>
    private static AiGeneratedFileRef? TryReadFileCard(ChatToolCall call)
    {
        if (call.Function.Name != FileCardToolName || !IsJsonObject(call.Function.Arguments))
            return null;

        using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(call.Function.Arguments) ? "{}" : call.Function.Arguments);
        string? Text(string property) =>
            doc.RootElement.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()?.Trim() : null;

        return Text("attachmentId") is { } id && ExactAttachmentIdRegex().IsMatch(id)
            ? new AiGeneratedFileRef(id, Text("fileName"))
            : null;
    }

    private sealed record PendingToolApproval(ulong UserId, string ToolName, string Arguments, string? ResultJson);

    private sealed record ApprovalRewrite(string ToolName, string Arguments, string? ResultJson);

    private static object? ConvertAgUiContent(JsonElement? element)
    {
        if (element is null || element.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
            return null;

        if (element.Value.ValueKind == JsonValueKind.String)
            return element.Value.GetString() ?? string.Empty;

        if (element.Value.ValueKind == JsonValueKind.Array)
        {
            var parts = new List<ChatContentPart>();
            foreach (var item in element.Value.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object)
                    continue;

                var type = item.TryGetProperty("type", out var tProp) ? tProp.GetString() : null;
                if (type == "text" && item.TryGetProperty("text", out var txtProp))
                {
                    var text = txtProp.GetString();
                    if (!string.IsNullOrEmpty(text))
                        parts.Add(new ChatContentPart("text", Text: text));
                }
                else if (type == "image_url" && item.TryGetProperty("image_url", out var imgProp) &&
                         imgProp.ValueKind == JsonValueKind.Object &&
                         imgProp.TryGetProperty("url", out var urlProp) &&
                         !string.IsNullOrWhiteSpace(urlProp.GetString()))
                {
                    parts.Add(new ChatContentPart("image_url", ImageUrl: new ChatImageUrl(urlProp.GetString()!)));
                }
                else if (type == "file" && item.TryGetProperty("file", out var fileProp) &&
                         fileProp.ValueKind == JsonValueKind.Object &&
                         fileProp.TryGetProperty("file_data", out var fileDataProp))
                {
                    var fileData = fileDataProp.GetString();
                    var fileName = fileProp.TryGetProperty("filename", out var fnProp) && !string.IsNullOrWhiteSpace(fnProp.GetString())
                        ? fnProp.GetString()!.Trim()
                        : "attachment";

                    if (!string.IsNullOrWhiteSpace(fileData) && fileData.Length <= MaxInlineFileBase64Chars)
                    {
                        var mime = ExtractMimeFromDataUrl(fileData);
                        if (mime is null || AllowedInputFileMimeTypes.Contains(mime))
                            parts.Add(new ChatContentPart("file", File: new ChatFilePart(fileName, fileData)));
                    }
                }
                else if (type == "binary" &&
                         item.TryGetProperty("mimeType", out var mimeProp) &&
                         item.TryGetProperty("data", out var dataProp))
                {
                    var mime = mimeProp.GetString()?.Split(';')[0].Trim();
                    var data = dataProp.GetString();
                    if (!string.IsNullOrWhiteSpace(mime) && !string.IsNullOrWhiteSpace(data) &&
                        data.Length <= MaxInlineFileBase64Chars)
                    {
                        var dataUrl = data.StartsWith("data:", StringComparison.OrdinalIgnoreCase)
                            ? data
                            : $"data:{mime};base64,{data}";

                        if (mime.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                        {
                            parts.Add(new ChatContentPart("image_url", ImageUrl: new ChatImageUrl(dataUrl)));
                        }
                        else if (AllowedInputFileMimeTypes.Contains(mime))
                        {
                            var fileName = item.TryGetProperty("filename", out var fnProp) && !string.IsNullOrWhiteSpace(fnProp.GetString())
                                ? fnProp.GetString()!.Trim()
                                : item.TryGetProperty("name", out var nameProp) && !string.IsNullOrWhiteSpace(nameProp.GetString())
                                    ? nameProp.GetString()!.Trim()
                                    : DefaultFileNameForMime(mime);
                            parts.Add(new ChatContentPart("file", File: new ChatFilePart(fileName, dataUrl)));
                        }
                    }
                }
            }

            return parts.Count > 0 ? parts : string.Empty;
        }

        return element.Value.GetRawText();
    }

    private static string? TryExtractResponseThreadId(HttpResponseMessage response)
    {
        if (response.Headers.TryGetValues("x-thread-id", out var values))
        {
            var id = values.FirstOrDefault()?.Trim();
            if (!string.IsNullOrWhiteSpace(id))
                return id;
        }
        return null;
    }

    private static string? ExtractMimeFromDataUrl(string dataUrl)
    {
        if (!dataUrl.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            return null;
        var semiIdx = dataUrl.IndexOf(';');
        if (semiIdx <= 5)
            return null;
        return dataUrl[5..semiIdx].Trim();
    }

    private static string DefaultFileNameForMime(string mime) => mime.ToLowerInvariant() switch
    {
        "application/pdf" => "attachment.pdf",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document" => "attachment.docx",
        "application/vnd.openxmlformats-officedocument.presentationml.presentation" => "attachment.pptx",
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" => "attachment.xlsx",
        "text/markdown" => "attachment.md",
        "text/csv" => "attachment.csv",
        "application/json" => "attachment.json",
        _ => "attachment.txt"
    };

    private static IReadOnlyList<AiGeneratedFileRef> CollectGeneratedFiles(string assistantText, IEnumerable<string> extraFragments)
    {
        var map = new Dictionary<string, string?>(StringComparer.Ordinal);
        ExtractGeneratedFilesInto(assistantText, map);
        foreach (var fragment in extraFragments)
            ExtractGeneratedFilesInto(fragment, map);

        return map.Select(kv => new AiGeneratedFileRef(kv.Key, kv.Value)).ToList();
    }

    private static IReadOnlyList<AiGeneratedFileRef> ExtractGeneratedFiles(string text)
    {
        var map = new Dictionary<string, string?>(StringComparer.Ordinal);
        ExtractGeneratedFilesInto(text, map);
        return map.Select(kv => new AiGeneratedFileRef(kv.Key, kv.Value)).ToList();
    }

    private static void ExtractGeneratedFilesInto(string? text, Dictionary<string, string?> map)
    {
        if (string.IsNullOrWhiteSpace(text))
            return;

        foreach (Match m in NamedAttachmentRegex().Matches(text))
        {
            var id = m.Groups["id"].Value;
            var name = m.Groups["name"].Value.Trim();
            if (!string.IsNullOrEmpty(id))
                map[id] = string.IsNullOrWhiteSpace(name) ? map.GetValueOrDefault(id) : name;
        }

        foreach (Match m in AnyAttachmentIdRegex().Matches(text))
        {
            var id = m.Value;
            if (!map.ContainsKey(id))
                map[id] = null;
        }
    }

    [GeneratedRegex(@"^att_[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$")]
    private static partial Regex ExactAttachmentIdRegex();

    [GeneratedRegex(@"att_[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}")]
    private static partial Regex AnyAttachmentIdRegex();

    [GeneratedRegex(@"\[file:\s*(?<name>[^\]·]+?)\s*·\s*attachment\s+(?<id>att_[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})\]")]
    private static partial Regex NamedAttachmentRegex();

    private static string ExtractAgUiTextContent(JsonElement? element)
    {
        if (element is null || element.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
            return string.Empty;
        if (element.Value.ValueKind == JsonValueKind.String)
            return element.Value.GetString() ?? string.Empty;
        return element.Value.GetRawText();
    }

    private sealed class StreamingToolCallAccumulator
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool HasGatewayId { get; set; }
        public bool Started { get; set; }
        public StringBuilder Arguments { get; } = new();

        /// <summary>The gateway wraps arguments that are not valid JSON like this and refuses the call; the model then tries again.</summary>
        public bool HasInvalidArguments
        {
            get
            {
                const string marker = "{\"_invalid_json\"";
                return Arguments.Length >= marker.Length && Arguments.ToString(0, marker.Length) == marker;
            }
        }
    }

    private sealed record ChatRequest(
        string Model,
        List<object> Messages,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? User = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ChatTool[]? Tools = null,
        [property: JsonPropertyName("tool_choice"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ToolChoice = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] bool? Stream = null);

    private sealed record StreamChatChunk(StreamChatChoice[]? Choices);
    private sealed record StreamChatChoice(
        StreamChatDelta? Delta,
        [property: JsonPropertyName("finish_reason")] string? FinishReason = null);
    private sealed record StreamChatDelta(
        string? Content = null,
        [property: JsonPropertyName("tool_calls")] StreamChatToolCallDelta[]? ToolCalls = null);
    private sealed record StreamChatToolCallDelta(
        int Index,
        string? Id = null,
        StreamChatToolCallFunctionDelta? Function = null);
    private sealed record StreamChatToolCallFunctionDelta(
        string? Name = null,
        string? Arguments = null);

    private sealed record ChatTool(string Type, ChatToolFunction Function);
    private sealed record ChatToolFunction(string Name, string Description, object Parameters);

    private sealed record ChatUserMessage(string Role, object Content);

    private sealed record ChatAssistantToolMessage(
        string Role,
        string? Content,
        [property: JsonPropertyName("tool_calls")] ChatToolCall[] ToolCalls);

    private sealed record ChatToolResultMessage(
        string Role,
        [property: JsonPropertyName("tool_call_id")] string ToolCallId,
        string Content);

    private sealed record ChatContentPart(
        string Type,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Text = null,
        [property: JsonPropertyName("image_url"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        ChatImageUrl? ImageUrl = null,
        [property: JsonPropertyName("file"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        ChatFilePart? File = null);

    private sealed record ChatImageUrl(string Url);

    private sealed record ChatFilePart(
        [property: JsonPropertyName("filename")] string Filename,
        [property: JsonPropertyName("file_data")] string FileData);

    private sealed record ChatResponse(ChatChoice[]? Choices);
    private sealed record ChatChoice(ChatReply? Message);

    private sealed record ChatReply(
        string? Content,
        [property: JsonPropertyName("tool_calls")] ChatToolCall[]? ToolCalls = null);

    private sealed record ChatToolCall(
        string Id,
        string Type,
        ChatToolCallFunction Function);

    private sealed record ChatToolCallFunction(
        string Name,
        string Arguments);
}
