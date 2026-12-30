using System.Globalization;
using System.Net;
using System.Net.Mail;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Application.Common.Configs;
using Application.Common.Constants;
using Application.Common.Localization;
using Application.Common.Models;
using Application.Handlers.Dashboard.DTOs;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Application.Interfaces.Services.AiChat;
using Application.Interfaces.Services.Mcp;
using Domain.Enums;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services.AiChat;

/// <summary>
/// BOD business tools for the AI assistant: revenue by period, user lookup and approved email sending.
/// Each tool re-checks the caller's policies; <c>send_email</c> only runs after the user approves it in chat.
/// </summary>
public sealed partial class AiBusinessToolExecutor(
    MebiCoreDbContext db,
    IExecutiveDashboardService dashboardService,
    IDateTimeService dateTimeService,
    IEmailService emailService,
    IAiChatExchangeRepository exchangeRepository,
    IEnumerable<IMcpDocumentSource> documentSources,
    IServiceProvider serviceProvider,
    IOptions<AiChatConfig> options,
    ILogger<AiBusinessToolExecutor> logger)
{
    public const string GetRevenueTool = "get_revenue";
    public const string SearchUsersTool = "search_users";
    public const string SendEmailTool = "send_email";
    public const string SendEmailsTool = "send_emails";

    private const int MaxRevenuePeriods = 24;
    private const int MaxRecipients = 10;
    private const int MaxBatchEmails = 10;
    // A solution has up to 20 subsystems in its three steps, and one document each. The proposal, profile and quote come on top.
    private const int MaxAttachments = 25;
    // Postmark accepts 10 MB per message after base64 encoding, which is about 7 MB of files.
    private const long MaxAttachmentBytes = 7 * 1024 * 1024;
    private const long MaxTotalAttachmentBytes = 7 * 1024 * 1024;

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    private static readonly string[] Granularities = ["week", "month", "quarter", "year"];

    public bool Handles(string toolName) =>
        toolName is GetRevenueTool or SearchUsersTool or SendEmailTool or SendEmailsTool;

    public IEnumerable<AiToolDefinition> GetToolDefinitions(McpCallerPermissions caller)
    {
        if (caller.Has(Permissions.Dashboard.ExecutiveRead))
        {
            yield return new AiToolDefinition(
                GetRevenueTool,
                "Get BOD company revenue split into periods (week, month, quarter or year), with the breakdown by segment (PROJECT, SAAS, DIGITAL_TRANSFORMATION, TRAINING, OTHER). Same figures as the Executive dashboard. Amounts are in full currency units (VND), not millions. Show the result with ui_chart and ui_stats.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        granularity = new { type = "string", @enum = Granularities, description = "Period size. Default month." },
                        from = new { type = "string", format = "date", description = "Optional first day (YYYY-MM-DD). Default: enough periods back to show a trend (8 weeks, 6 months, 4 quarters or 3 years)." },
                        to = new { type = "string", format = "date", description = "Optional last day (YYYY-MM-DD). Default today." },
                        currency = new { type = "string", description = "Optional ISO currency filter, e.g. VND." }
                    }
                });
        }

        if (caller.Has(Permissions.User.ReadAll))
        {
            yield return new AiToolDefinition(
                SearchUsersTool,
                "Search BOD users (colleagues) by name, nickname, username or email. Returns profile, roles and manager"
                + (caller.Has(Permissions.Hr.Read) ? ", and HR info (employee code, department, job title, join date)" : string.Empty)
                + ". Only for people who work at Mebisoft: for a customer or another outside contact use search_customers, then the internet.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        query = new { type = "string", description = "Part of the name, nickname, username or email. Omit to list users." },
                        limit = new { type = "integer", minimum = 1, maximum = 20, description = "Maximum users to return (default 10)." }
                    }
                });
        }

        if (caller.Has(Permissions.Ai.SendEmail))
        {
            yield return new AiToolDefinition(
                SendEmailTool,
                "Send a real email on behalf of the current user. Call it directly with the final content: the system automatically shows the user an approval card and only sends after they approve. Never ask for approval in text, and never say an email was sent unless the result has sent=true. Attach files you generated (attachmentId att_...) or BOD documents (source + documentId from list_documents, get_solution_catalog or search_knowledge), at most 7 MB of files per email. An email with a solution or a proposal carries one document for every subsystem of the solution.",
                EmailSchema(),
                RequiresApproval: true);

            yield return new AiToolDefinition(
                SendEmailsTool,
                "Send several real emails in one go, e.g. one tailored email per customer of a list, each with its own recipients and attachments. The user approves the whole batch on one card, then each email is sent on its own. Same rules as send_email: never say an email was sent unless its result has sent=true.",
                new
                {
                    type = "object",
                    required = new[] { "emails" },
                    properties = new
                    {
                        emails = new { type = "array", minItems = 1, maxItems = MaxBatchEmails, items = EmailSchema() }
                    }
                },
                RequiresApproval: true);
        }
    }

    private static object EmailSchema() => new
    {
        type = "object",
        required = new[] { "to", "subject", "body" },
        properties = new
        {
            to = new { type = "array", items = new { type = "string", format = "email" }, minItems = 1, maxItems = MaxRecipients },
            cc = new { type = "array", items = new { type = "string", format = "email" }, maxItems = MaxRecipients },
            subject = new { type = "string", maxLength = 200 },
            body = new { type = "string", description = "Email body as plain text or simple HTML." },
            attachments = new
            {
                type = "array",
                maxItems = MaxAttachments,
                description = "Files to attach, at most 7 MB together. For a solution or a proposal: the proposal file, then one document per subsystem.",
                items = new
                {
                    type = "object",
                    properties = new
                    {
                        attachmentId = new { type = "string", description = "A file you generated: att_<uuid>." },
                        source = new { type = "string", description = "BOD document source as the tools return it, e.g. company or product." },
                        documentId = new { type = "integer", description = "BOD document id as the tools return it, with its source." }
                    }
                }
            }
        }
    };

    /// <summary>
    /// Checks the files attached to an email from their size, without downloading them: the stored size of a BOD document,
    /// and the size Diwus states for a file the assistant generated. A file of unknown size is only checked when the email
    /// is sent.
    /// </summary>
    public async Task<string?> FindProblemBeforeApprovalAsync(
        McpCallerPermissions caller,
        string toolName,
        string? argumentsJson,
        CancellationToken cancellationToken)
    {
        if (toolName is SendEmailTool or SendEmailsTool && !caller.Has(Permissions.Ai.SendEmail))
            return "Access denied: requires Ai.SendEmail.";

        if (ParseArgs(argumentsJson) is not { } args)
            return null;

        List<JsonObject> emails = toolName switch
        {
            SendEmailTool => [args],
            SendEmailsTool when args["emails"] is JsonArray items => items.OfType<JsonObject>().ToList(),
            _ => []
        };

        var problems = new List<string>();
        for (var i = 0; i < emails.Count; i++)
        {
            var prefix = toolName == SendEmailsTool ? $"Email {i + 1}: " : string.Empty;
            foreach (var problem in await FindAttachmentProblemsAsync(caller, emails[i], cancellationToken))
                problems.Add(prefix + problem);
        }

        return problems.Count == 0
            ? null
            : $"{string.Join(" ", problems)} Nothing was sent and the user was not asked to approve. Correct the attachments and call the tool again. " +
              "Replace a file that is too large or not accessible with a smaller document about the same subsystem; leave it out only when there is none, and tell the user which one and why. " +
              "Files that are only too large together all stay: split them over several emails to the same recipients in one send_emails call, the proposal in the first, with (1/2), (2/2) in the subjects.";
    }

    private async Task<List<string>> FindAttachmentProblemsAsync(
        McpCallerPermissions caller,
        JsonObject email,
        CancellationToken cancellationToken)
    {
        var items = GetAttachmentItems(email);
        if (items.Count > MaxAttachments)
            return [$"At most {MaxAttachments} attachments."];

        var problems = new List<string>();
        var files = new List<(string Name, long Bytes)>();
        foreach (var item in items)
        {
            if (AiDocumentToolExecutor.GetString(item, "attachmentId") is { Length: > 0 } attachmentId)
            {
                var size = await GetGeneratedFileSizeAsync(caller, attachmentId, cancellationToken);
                if (size > MaxAttachmentBytes)
                    problems.Add($"Attachment {attachmentId} is larger than 7 MB.");
                else if (size is not null)
                    files.Add((attachmentId, size.Value));
                continue;
            }

            var sourceKey = AiDocumentToolExecutor.GetString(item, "source");
            var documentId = AiDocumentToolExecutor.GetUlong(item, "documentId");
            var source = documentSources.FirstOrDefault(s =>
                string.Equals(s.SourceKey, sourceKey, StringComparison.OrdinalIgnoreCase) && s.CanAccess(caller));
            if (source is null || documentId is null or 0)
            {
                problems.Add("Each attachment needs attachmentId, or an accessible source and documentId.");
                continue;
            }

            var file = await source.GetFileMetadataAsync(caller, documentId.Value, cancellationToken);
            if (file is null)
                problems.Add($"Document {sourceKey}:{documentId} not found or not accessible.");
            else if (file.SizeBytes > MaxAttachmentBytes)
                problems.Add($"Document {sourceKey}:{documentId} ({file.FileName}) is larger than 7 MB.");
            else
                files.Add(($"{sourceKey}:{documentId} ({file.FileName})", file.SizeBytes));
        }

        if (files.Sum(f => f.Bytes) > MaxTotalAttachmentBytes)
        {
            var sizes = files.Select(f => string.Create(CultureInfo.InvariantCulture, $"{f.Name} {f.Bytes / 1048576d:0.0} MB"));
            problems.Add($"Attachments exceed 7 MB in total: {string.Join("; ", sizes)}.");
        }

        return problems;
    }

    /// <summary>
    /// The size of a file the assistant generated, or null when it is not known: Diwus did not state it, or the file is
    /// not on record for this user yet, as in the turn that made it.
    /// </summary>
    private async Task<long?> GetGeneratedFileSizeAsync(
        McpCallerPermissions caller,
        string attachmentId,
        CancellationToken cancellationToken)
    {
        if (!caller.IsSuperAdministrator &&
            !await exchangeRepository.CanUserAccessGeneratedFileAsync(caller.UserId, attachmentId, cancellationToken))
            return null;

        // Only the response headers are read; disposing drops the content.
        var download = await serviceProvider.GetRequiredService<IAiChatClient>()
            .DownloadGeneratedFileAsync(attachmentId, cancellationToken);
        using var owner = download.ResponseOwner;
        return download.StatusCode == HttpStatusCode.OK ? download.SizeBytes : null;
    }

    /// <summary>The attachments of an email, each once: one document may cover several subsystems.</summary>
    private static List<JsonObject> GetAttachmentItems(JsonObject email) =>
        email["attachments"] is JsonArray items
            ? items.OfType<JsonObject>()
                .DistinctBy(AttachmentKey)
                .ToList()
            : [];

    private static string AttachmentKey(JsonObject item) =>
        AiDocumentToolExecutor.GetString(item, "attachmentId") is { Length: > 0 } attachmentId
            ? attachmentId
            : $"{AiDocumentToolExecutor.GetString(item, "source")?.ToLowerInvariant()}:{AiDocumentToolExecutor.GetUlong(item, "documentId")}";

    public async Task<AiApprovalPrompt> DescribeApprovalAsync(
        McpCallerPermissions caller,
        string toolName,
        string? argumentsJson,
        CancellationToken cancellationToken)
    {
        var args = ParseArgs(argumentsJson) ?? new JsonObject();

        if (toolName == SendEmailsTool)
            return await DescribeBatchApprovalAsync(caller, args, cancellationToken);

        if (toolName != SendEmailTool)
        {
            return new AiApprovalPrompt(
                L.Get("AiApproval_ActionTitle"),
                L.Get("AiApproval_ActionSummary", toolName),
                argumentsJson ?? "{}",
                "high",
                L.Get("AiApproval_Approve"),
                L.Get("AiApproval_Reject"));
        }

        var to = string.Join(", ", GetStringArray(args, "to"));
        var cc = string.Join(", ", GetStringArray(args, "cc"));
        var subject = AiDocumentToolExecutor.GetString(args, "subject") ?? string.Empty;
        var body = HtmlToText(AiDocumentToolExecutor.GetString(args, "body") ?? string.Empty);
        if (body.Length > 1200) body = body[..1200] + "…";
        var attachments = await DescribeAttachmentsAsync(caller, args, cancellationToken);

        var lines = new List<string> { $"{L.Get("AiApproval_EmailTo")}: {to}" };
        if (cc.Length > 0) lines.Add($"Cc: {cc}");
        lines.Add($"{L.Get("AiApproval_EmailSubject")}: {subject}");
        if (attachments.Count > 0) lines.Add($"{L.Get("AiApproval_EmailAttachments")}: {string.Join(", ", attachments)}");
        lines.Add(string.Empty);
        lines.Add(body);

        return new AiApprovalPrompt(
            L.Get("AiApproval_SendEmailTitle"),
            L.Get("AiApproval_SendEmailSummary"),
            string.Join('\n', lines),
            "high",
            L.Get("AiApproval_SendEmailApprove"),
            L.Get("AiApproval_SendEmailReject"));
    }

    public async Task<AiToolExecutionResult> ExecuteAsync(
        McpCallerPermissions caller,
        string toolName,
        string? argumentsJson,
        CancellationToken cancellationToken)
    {
        var args = ParseArgs(argumentsJson);
        if (args is null)
            return Error("Invalid tool arguments JSON.");

        return toolName switch
        {
            GetRevenueTool => caller.Has(Permissions.Dashboard.ExecutiveRead)
                ? await GetRevenueAsync(args, cancellationToken)
                : Error("Access denied: requires Dashboard.ExecutiveRead."),
            SearchUsersTool => caller.Has(Permissions.User.ReadAll)
                ? await SearchUsersAsync(caller, args, cancellationToken)
                : Error("Access denied: requires User.ReadAll."),
            SendEmailTool => caller.Has(Permissions.Ai.SendEmail)
                ? await SendEmailAsync(caller, args, cancellationToken)
                : Error("Access denied: requires Ai.SendEmail."),
            SendEmailsTool => caller.Has(Permissions.Ai.SendEmail)
                ? await SendEmailsAsync(caller, args, cancellationToken)
                : Error("Access denied: requires Ai.SendEmail."),
            _ => Error($"Unknown tool: {toolName}")
        };
    }

    private async Task<AiToolExecutionResult> GetRevenueAsync(JsonObject args, CancellationToken cancellationToken)
    {
        var granularity = (AiDocumentToolExecutor.GetString(args, "granularity") ?? "month").ToLowerInvariant();
        if (!Granularities.Contains(granularity))
            return Error("granularity must be one of week, month, quarter, year.");

        var today = DateOnly.FromDateTime(dateTimeService.SeaNow);
        if (!TryParseDate(args, "from", out var from) || !TryParseDate(args, "to", out var to))
            return Error("from and to must be dates in YYYY-MM-DD format.");

        var end = to ?? today;
        if (end > today) end = today;
        var defaultCount = granularity switch { "week" => 8, "month" => 6, "quarter" => 4, _ => 3 };
        var start = PeriodStart(from ?? StepBack(PeriodStart(end, granularity), granularity, defaultCount - 1), granularity);
        if (start > end)
            return Error("from must be on or before to.");

        var currency = AiDocumentToolExecutor.GetString(args, "currency")?.ToUpperInvariant();
        var periods = new List<object>();
        decimal total = 0m;
        var resolvedCurrency = currency ?? "VND";

        for (var cursor = start; cursor <= end; cursor = NextPeriodStart(cursor, granularity))
        {
            if (periods.Count == MaxRevenuePeriods)
                return Error($"Too many periods (more than {MaxRevenuePeriods}). Use a larger granularity or a shorter range.");

            var periodEnd = NextPeriodStart(cursor, granularity).AddDays(-1);
            if (periodEnd > end) periodEnd = end;

            var overview = await dashboardService.GetOverviewAsync(new ExecutiveDashboardFilterRequest
            {
                PeriodType = DashboardPeriodType.Custom,
                FromDate = cursor,
                ToDate = periodEnd,
                Currency = currency
            }, cancellationToken);

            var revenue = overview.RevenueBySegment;
            resolvedCurrency = revenue.Currency;
            total += revenue.TotalRevenue;
            periods.Add(new
            {
                label = PeriodLabel(cursor, granularity),
                from = cursor,
                to = periodEnd,
                revenue = revenue.TotalRevenue,
                segments = revenue.Items.Select(i => new { key = i.Key, revenue = i.Revenue, percentage = i.Percentage }),
                financialDataComplete = overview.FinancialPerformance.IsComplete
            });
        }

        return Ok(new
        {
            granularity,
            from = start,
            to = end,
            currency = resolvedCurrency,
            totalRevenue = total,
            periods,
            note = "Revenue recognized in each period, all segments, same basis as the Executive dashboard. Amounts in full currency units."
        });
    }

    private async Task<AiToolExecutionResult> SearchUsersAsync(
        McpCallerPermissions caller,
        JsonObject args,
        CancellationToken cancellationToken)
    {
        var term = AiDocumentToolExecutor.GetString(args, "query");
        var limit = Math.Clamp(AiDocumentToolExecutor.GetInt(args, "limit") ?? 10, 1, 20);

        var query = db.Users.AsNoTracking().Where(u => u.DeletedAt == null);
        if (!string.IsNullOrWhiteSpace(term))
        {
            var pattern = $"%{term.Replace("%", "\\%").Replace("_", "\\_")}%";
            query = query.Where(u =>
                (u.FirstName != null && EF.Functions.ILike(u.FirstName, pattern)) ||
                (u.LastName != null && EF.Functions.ILike(u.LastName, pattern)) ||
                (u.LastName != null && u.FirstName != null && EF.Functions.ILike(u.LastName + " " + u.FirstName, pattern)) ||
                (u.NickName != null && EF.Functions.ILike(u.NickName, pattern)) ||
                (u.UserName != null && EF.Functions.ILike(u.UserName, pattern)) ||
                (u.Email != null && EF.Functions.ILike(u.Email, pattern)));
        }

        var users = await query
            .OrderBy(u => u.FirstName).ThenBy(u => u.LastName)
            .Take(limit)
            .Select(u => new
            {
                u.Id,
                u.FirstName,
                u.LastName,
                u.UserName,
                u.NickName,
                u.Email,
                u.PhoneNumber,
                u.IsActive,
                u.Status,
                u.LastLogin,
                Manager = u.Manager == null ? null : new { u.Manager.LastName, u.Manager.FirstName, u.Manager.Email },
                Roles = u.UserRoles.Where(r => r.Role.IsActive).Select(r => r.Role.Name).ToList()
            })
            .ToListAsync(cancellationToken);

        if (users.Count == 0 && !string.IsNullOrWhiteSpace(term))
        {
            return Ok(new
            {
                totalReturned = 0,
                users = Array.Empty<object>(),
                note = "No colleague matches. If this is someone outside Mebisoft, use search_customers, then look them up on the internet."
            });
        }

        var emails = users
            .Where(u => !string.IsNullOrWhiteSpace(u.Email))
            .Select(u => u.Email!.ToLower())
            .ToList();
        var canReadHr = caller.Has(Permissions.Hr.Read);
        var employees = emails.Count == 0 || !canReadHr
            ? []
            : await db.HrEmployees.AsNoTracking()
                .Where(e => e.Email != null && emails.Contains(e.Email.ToLower()) && !e.IsDeletedAtSource)
                .Select(e => new { e.Email, e.EmployeeCode, e.DepartmentName, e.JobTitle, e.Status, e.JoinDate, e.ResignDate, e.Phone })
                .ToListAsync(cancellationToken);
        var employeeByEmail = employees
            .GroupBy(e => e.Email!.ToLowerInvariant())
            .ToDictionary(g => g.Key, g => g.First());

        return Ok(new
        {
            totalReturned = users.Count,
            users = users.Select(u =>
            {
                var employee = u.Email is null ? null : employeeByEmail.GetValueOrDefault(u.Email.ToLowerInvariant());
                return new
                {
                    userId = u.Id,
                    fullName = $"{u.LastName} {u.FirstName}".Trim() is { Length: > 0 } name ? name : u.UserName,
                    u.NickName,
                    u.UserName,
                    u.Email,
                    phone = u.PhoneNumber ?? employee?.Phone,
                    u.IsActive,
                    status = u.Status.ToString(),
                    u.LastLogin,
                    roles = u.Roles,
                    manager = u.Manager == null ? null : new { fullName = $"{u.Manager.LastName} {u.Manager.FirstName}".Trim(), email = u.Manager.Email },
                    hr = employee == null ? null : new
                    {
                        employee.EmployeeCode,
                        department = employee.DepartmentName,
                        employee.JobTitle,
                        status = employee.Status.ToString(),
                        employee.JoinDate,
                        employee.ResignDate
                    }
                };
            }),
            note = canReadHr ? null : "HR info is left out because the user has no permission to read it (Hr.Read)."
        });
    }

    private async Task<AiToolExecutionResult> SendEmailAsync(
        McpCallerPermissions caller,
        JsonObject args,
        CancellationToken cancellationToken)
    {
        var outcome = await SendOneEmailAsync(caller, args, cancellationToken);
        if (outcome.InvalidReason is not null)
            return Error(outcome.InvalidReason);

        return Ok(new
        {
            sent = outcome.Sent,
            to = outcome.To,
            cc = outcome.Cc,
            subject = outcome.Subject,
            attachments = outcome.Attachments,
            error = outcome.Error,
            blocked = outcome.Blocked
        });
    }

    /// <summary>A batch approved on one card; every email is still checked and sent on its own.</summary>
    private async Task<AiToolExecutionResult> SendEmailsAsync(
        McpCallerPermissions caller,
        JsonObject args,
        CancellationToken cancellationToken)
    {
        if (!args.TryGetPropertyValue("emails", out var node) || node is not JsonArray items || items.Count is 0 or > MaxBatchEmails)
            return Error($"Provide 1 to {MaxBatchEmails} emails.");

        var results = new List<object>(items.Count);
        var sentCount = 0;
        for (var i = 0; i < items.Count; i++)
        {
            if (items[i] is not JsonObject email)
            {
                results.Add(new { index = i + 1, sent = false, error = "Each email must be an object with to, subject and body." });
                continue;
            }

            var outcome = await SendOneEmailAsync(caller, email, cancellationToken);
            if (outcome.Sent)
                sentCount++;
            results.Add(new
            {
                index = i + 1,
                sent = outcome.Sent,
                to = outcome.To,
                subject = outcome.Subject,
                attachments = outcome.Attachments,
                error = outcome.InvalidReason ?? outcome.Error,
                blocked = outcome.Blocked
            });
        }

        return Ok(new { sentCount, failedCount = items.Count - sentCount, results });
    }

    private async Task<EmailSendOutcome> SendOneEmailAsync(
        McpCallerPermissions caller,
        JsonObject args,
        CancellationToken cancellationToken)
    {
        var to = GetStringArray(args, "to");
        var cc = GetStringArray(args, "cc");
        var subject = AiDocumentToolExecutor.GetString(args, "subject");
        var body = AiDocumentToolExecutor.GetString(args, "body");

        EmailSendOutcome Invalid(string reason) => new(false, to, cc, subject, [], null, null, reason);

        if (to.Count is 0 or > MaxRecipients || cc.Count > MaxRecipients)
            return Invalid($"Provide 1 to {MaxRecipients} 'to' recipients and at most {MaxRecipients} 'cc'.");
        var invalid = to.Concat(cc).Where(e => !MailAddress.TryCreate(e, out _)).ToList();
        if (invalid.Count > 0)
            return Invalid($"Invalid email address: {string.Join(", ", invalid)}.");
        if (string.IsNullOrWhiteSpace(subject) || subject.Length > 200)
            return Invalid("subject is required (at most 200 characters).");
        if (string.IsNullOrWhiteSpace(body))
            return Invalid("body is required.");

        var allowlist = options.Value.EmailRecipientAllowlist;
        if (allowlist.Count > 0)
        {
            var blocked = to.Concat(cc).Where(e => !IsAllowedRecipient(e, allowlist)).ToList();
            if (blocked.Count > 0)
            {
                logger.LogWarning("AI send_email blocked by recipient allowlist for user {UserId}", caller.UserId);
                return new EmailSendOutcome(
                    false, to, cc, subject, [],
                    "Recipient not allowed by the AiChat:EmailRecipientAllowlist setting on this server. Nothing was sent.",
                    blocked, null);
            }
        }

        var (attachments, attachmentError) = await LoadAttachmentsAsync(caller, args, cancellationToken);
        if (attachmentError is not null)
            return Invalid(attachmentError);

        var sent = await emailService.SendEmailAsync(new EmailData
        {
            ToEmails = to,
            CcEmails = cc,
            Subject = subject.Trim(),
            BodyHtml = LooksLikeHtml(body) ? body : PlainTextToHtml(body),
            Attachments = attachments
        }, cancellationToken);

        logger.LogInformation("AI send_email for user {UserId}: sent={Sent}, recipients={Count}", caller.UserId, sent, to.Count + cc.Count);
        return new EmailSendOutcome(
            sent, to, cc, subject,
            attachments.Select(a => a.FileName).ToList(),
            sent ? null : "The mail server did not accept the email.",
            null, null);
    }

    private async Task<AiApprovalPrompt> DescribeBatchApprovalAsync(
        McpCallerPermissions caller,
        JsonObject args,
        CancellationToken cancellationToken)
    {
        var emails = args.TryGetPropertyValue("emails", out var node) && node is JsonArray items
            ? items.OfType<JsonObject>().ToList()
            : [];
        var lines = new List<string>();
        for (var i = 0; i < emails.Count; i++)
        {
            var email = emails[i];
            if (i > 0)
                lines.Add(string.Empty);
            lines.Add($"{i + 1}. {L.Get("AiApproval_EmailTo")}: {string.Join(", ", GetStringArray(email, "to"))}");
            var cc = GetStringArray(email, "cc");
            if (cc.Count > 0)
                lines.Add($"   Cc: {string.Join(", ", cc)}");
            lines.Add($"   {L.Get("AiApproval_EmailSubject")}: {AiDocumentToolExecutor.GetString(email, "subject") ?? string.Empty}");
            var attachments = await DescribeAttachmentsAsync(caller, email, cancellationToken);
            if (attachments.Count > 0)
                lines.Add($"   {L.Get("AiApproval_EmailAttachments")}: {string.Join(", ", attachments)}");
            var body = HtmlToText(AiDocumentToolExecutor.GetString(email, "body") ?? string.Empty);
            if (body.Length > 400)
                body = body[..400] + "…";
            lines.Add("   " + body.Replace("\n", "\n   "));
        }

        var count = emails.Count;
        var details = string.Join('\n', lines);
        return new AiApprovalPrompt(
            L.Get("AiApproval_SendBatchEmailTitle", count),
            L.Get("AiApproval_SendBatchEmailSummary"),
            details,
            "high",
            L.Get("AiApproval_SendBatchEmailApprove", count),
            L.Get("AiApproval_SendEmailReject"));
    }

    private sealed record EmailSendOutcome(
        bool Sent,
        List<string> To,
        List<string> Cc,
        string? Subject,
        List<string> Attachments,
        string? Error,
        List<string>? Blocked,
        string? InvalidReason);

    private async Task<(List<EmailAttachment> Attachments, string? Error)> LoadAttachmentsAsync(
        McpCallerPermissions caller,
        JsonObject args,
        CancellationToken cancellationToken)
    {
        var result = new List<EmailAttachment>();
        var items = GetAttachmentItems(args);
        if (items.Count > MaxAttachments)
            return (result, $"At most {MaxAttachments} attachments.");

        long total = 0;
        var accessibleSources = documentSources.Where(s => s.CanAccess(caller))
            .ToDictionary(s => s.SourceKey, StringComparer.OrdinalIgnoreCase);

        foreach (var item in items)
        {
            EmailAttachment? attachment;
            string? error;
            try
            {
                (attachment, error) = await LoadAttachmentAsync(caller, item, accessibleSources, cancellationToken);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                // Reported, not thrown: a batch would lose which of its emails were already sent, and send them again.
                logger.LogWarning(ex, "AI email attachment {Attachment} could not be read", AttachmentKey(item));
                return (result, $"Attachment {AttachmentKey(item)} could not be read from storage.");
            }

            if (attachment is null)
                return (result, error);

            total += attachment.Content.Length;
            if (total > MaxTotalAttachmentBytes)
                return (result, "Attachments exceed 7 MB in total.");
            result.Add(attachment);
        }

        return (result, null);
    }

    private async Task<(EmailAttachment? Attachment, string? Error)> LoadAttachmentAsync(
        McpCallerPermissions caller,
        JsonObject item,
        Dictionary<string, IMcpDocumentSource> accessibleSources,
        CancellationToken cancellationToken)
    {
        var attachmentId = AiDocumentToolExecutor.GetString(item, "attachmentId");
        if (!string.IsNullOrWhiteSpace(attachmentId))
        {
            if (!caller.IsSuperAdministrator &&
                !await exchangeRepository.CanUserAccessGeneratedFileAsync(caller.UserId, attachmentId, cancellationToken))
                return (null, $"Attachment {attachmentId} not found or not yours.");

            var download = await serviceProvider.GetRequiredService<IAiChatClient>()
                .DownloadGeneratedFileAsync(attachmentId, cancellationToken);
            using var owner = download.ResponseOwner;
            if (download.StatusCode != HttpStatusCode.OK || download.Stream is null)
                return (null, $"Attachment {attachmentId} could not be downloaded.");

            var content = await ReadLimitedAsync(download.Stream, cancellationToken);
            return content is null
                ? (null, $"Attachment {attachmentId} is larger than 7 MB.")
                : (new EmailAttachment
                {
                    FileName = FileNameFromDisposition(download.ContentDisposition) ?? $"{attachmentId}.bin",
                    ContentType = download.ContentType ?? "application/octet-stream",
                    Content = content
                }, null);
        }

        var sourceKey = AiDocumentToolExecutor.GetString(item, "source");
        var documentId = AiDocumentToolExecutor.GetUlong(item, "documentId");
        if (sourceKey is null || documentId is null or 0 || !accessibleSources.TryGetValue(sourceKey, out var source))
            return (null, "Each attachment needs attachmentId, or an accessible source and documentId.");

        var metadata = await source.GetFileMetadataAsync(caller, documentId.Value, cancellationToken);
        var file = metadata is null ? null : await source.OpenFileStreamAsync(documentId.Value, cancellationToken);
        if (file is null)
            return (null, $"Document {sourceKey}:{documentId} not found or not accessible.");

        await using var stream = file.Stream;
        var bytes = await ReadLimitedAsync(stream, cancellationToken);
        return bytes is null
            ? (null, $"Document {sourceKey}:{documentId} is larger than 7 MB.")
            : (new EmailAttachment { FileName = file.FileName, ContentType = file.ContentType, Content = bytes }, null);
    }

    private static async Task<byte[]?> ReadLimitedAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
        {
            buffer.Write(chunk, 0, read);
            if (buffer.Length > MaxAttachmentBytes)
                return null;
        }
        return buffer.ToArray();
    }

    private static bool IsAllowedRecipient(string email, IReadOnlyCollection<string> allowlist) =>
        allowlist.Any(entry => entry.StartsWith('@')
            ? email.EndsWith(entry, StringComparison.OrdinalIgnoreCase)
            : string.Equals(email, entry, StringComparison.OrdinalIgnoreCase));

    /// <summary>The names of the files the user is about to approve. Ids mean nothing to them.</summary>
    private async Task<List<string>> DescribeAttachmentsAsync(
        McpCallerPermissions caller,
        JsonObject args,
        CancellationToken cancellationToken)
    {
        var names = new List<string>();
        foreach (var item in GetAttachmentItems(args))
        {
            var attachmentId = AiDocumentToolExecutor.GetString(item, "attachmentId");
            if (!string.IsNullOrWhiteSpace(attachmentId))
            {
                var generatedName = await db.AiChatGeneratedFiles.AsNoTracking()
                    .Where(f => f.AttachmentId == attachmentId && (caller.IsSuperAdministrator || f.UserId == caller.UserId))
                    .Select(f => f.FileName)
                    .FirstOrDefaultAsync(cancellationToken);
                names.Add(generatedName ?? L.Get("AiApproval_GeneratedFile"));
                continue;
            }

            var sourceKey = AiDocumentToolExecutor.GetString(item, "source");
            var documentId = AiDocumentToolExecutor.GetUlong(item, "documentId");
            var source = documentSources.FirstOrDefault(s =>
                string.Equals(s.SourceKey, sourceKey, StringComparison.OrdinalIgnoreCase) && s.CanAccess(caller));
            var file = source is null || documentId is null or 0
                ? null
                : await source.GetFileMetadataAsync(caller, documentId.Value, cancellationToken);
            names.Add(file?.FileName ?? L.Get("AiApproval_DocumentFallback", documentId?.ToString() ?? string.Empty));
        }

        return names;
    }

    private static string? FileNameFromDisposition(string? disposition)
    {
        if (string.IsNullOrWhiteSpace(disposition))
            return null;
        return System.Net.Http.Headers.ContentDispositionHeaderValue.TryParse(disposition, out var parsed)
            ? (parsed.FileNameStar ?? parsed.FileName)?.Trim('"')
            : null;
    }

    private static bool LooksLikeHtml(string text) => HtmlTagRegex().IsMatch(text);

    private static string PlainTextToHtml(string text) =>
        $"<div style=\"font-family:Arial,sans-serif;font-size:14px;line-height:1.5\">{WebUtility.HtmlEncode(text.Trim()).Replace("\r\n", "\n").Replace("\n", "<br>")}</div>";

    private static string HtmlToText(string html) =>
        LooksLikeHtml(html)
            ? WebUtility.HtmlDecode(HtmlTagRegex().Replace(BreakTagRegex().Replace(html, "\n"), string.Empty)).Trim()
            : html.Trim();

    private static DateOnly PeriodStart(DateOnly date, string granularity) => granularity switch
    {
        "week" => date.AddDays(-(((int)date.DayOfWeek + 6) % 7)),
        "month" => new DateOnly(date.Year, date.Month, 1),
        "quarter" => new DateOnly(date.Year, (date.Month - 1) / 3 * 3 + 1, 1),
        _ => new DateOnly(date.Year, 1, 1)
    };

    private static DateOnly NextPeriodStart(DateOnly start, string granularity) => granularity switch
    {
        "week" => start.AddDays(7),
        "month" => start.AddMonths(1),
        "quarter" => start.AddMonths(3),
        _ => start.AddYears(1)
    };

    private static DateOnly StepBack(DateOnly start, string granularity, int count) => granularity switch
    {
        "week" => start.AddDays(-7 * count),
        "month" => start.AddMonths(-count),
        "quarter" => start.AddMonths(-3 * count),
        _ => start.AddYears(-count)
    };

    private static string PeriodLabel(DateOnly start, string granularity)
    {
        var dateTime = start.ToDateTime(TimeOnly.MinValue);
        return granularity switch
        {
            "week" => $"W{ISOWeek.GetWeekOfYear(dateTime):00}/{ISOWeek.GetYear(dateTime)}",
            "month" => $"{start.Month:00}/{start.Year}",
            "quarter" => $"Q{(start.Month - 1) / 3 + 1}/{start.Year}",
            _ => start.Year.ToString(CultureInfo.InvariantCulture)
        };
    }

    private static bool TryParseDate(JsonObject args, string key, out DateOnly? value)
    {
        value = null;
        var raw = AiDocumentToolExecutor.GetString(args, key);
        if (string.IsNullOrWhiteSpace(raw))
            return true;
        if (!DateOnly.TryParseExact(raw, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            return false;
        value = parsed;
        return true;
    }

    private static List<string> GetStringArray(JsonObject args, string key)
    {
        if (!args.TryGetPropertyValue(key, out var node) || node is null)
            return [];
        if (node is JsonValue single && single.TryGetValue<string>(out var one))
            return one.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        if (node is not JsonArray array)
            return [];
        return array
            .Select(n => n is JsonValue v && v.TryGetValue<string>(out var s) ? s.Trim() : null)
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static JsonObject? ParseArgs(string? argumentsJson)
    {
        if (string.IsNullOrWhiteSpace(argumentsJson))
            return new JsonObject();
        try
        {
            return JsonNode.Parse(argumentsJson) as JsonObject;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static AiToolExecutionResult Ok(object payload) => new(JsonSerializer.Serialize(payload, JsonOptions));

    private static AiToolExecutionResult Error(string error) => Ok(new { error });

    [GeneratedRegex("<[a-zA-Z/][^>]*>")]
    private static partial Regex HtmlTagRegex();

    [GeneratedRegex("<br\\s*/?>|</p>|</div>|</li>", RegexOptions.IgnoreCase)]
    private static partial Regex BreakTagRegex();
}
