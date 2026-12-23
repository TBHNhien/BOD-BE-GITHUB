using System.Net;
using System.Net.Http.Json;
using System.Net.Mail;
using System.Text.Json;
using System.Text.Json.Serialization;
using Application.Common.Configs;
using Application.Common.Models;
using Application.Interfaces.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services;

public class PostmarkEmailService(
    HttpClient httpClient,
    IOptions<MailConfig> mailConfigOptions,
    ILogger<PostmarkEmailService> logger
) : IEmailService
{
    private const string ServerTokenHeader = "X-Postmark-Server-Token";

    // Postmark documents its fields in PascalCase, so keep the property names as they are.
    private static readonly JsonSerializerOptions PostmarkJson = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly MailConfig _mailConfig = mailConfigOptions.Value;

    public async Task<bool> SendEmailAsync(EmailData emailData, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_mailConfig.ServerToken))
        {
            logger.LogError("Email not sent: MailConfig:ServerToken is not configured.");
            return false;
        }

        try
        {
            var bodyHtml = emailData.BodyHtml ?? await ReadTemplateAsync(emailData.Template, cancellationToken);
            foreach (var kv in emailData.Data)
                bodyHtml = bodyHtml.Replace($"{{{{{kv.Key}}}}}", WebUtility.HtmlEncode(kv.Value) ?? string.Empty);

            var message = new PostmarkMessage(
                From: new MailAddress(emailData.FromEmail ?? _mailConfig.SenderEmail, _mailConfig.SenderName).ToString(),
                To: string.Join(",", emailData.ToEmails),
                Cc: emailData.CcEmails.Count > 0 ? string.Join(",", emailData.CcEmails) : null,
                Subject: emailData.Subject,
                HtmlBody: bodyHtml,
                MessageStream: _mailConfig.MessageStream,
                Attachments: emailData.Attachments.Count > 0
                    ? emailData.Attachments.Select(a => new PostmarkAttachment(a.FileName, a.Content, a.ContentType)).ToList()
                    : null);

            using var request = new HttpRequestMessage(HttpMethod.Post, "/email");
            request.Headers.Add(ServerTokenHeader, _mailConfig.ServerToken);
            request.Headers.Accept.ParseAdd("application/json");
            request.Content = JsonContent.Create(message, options: PostmarkJson);

            using var response = await httpClient.SendAsync(request, cancellationToken);
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogError("Postmark rejected the email ({StatusCode}): {Response}", (int)response.StatusCode, responseBody);
                return false;
            }

            var result = JsonSerializer.Deserialize<PostmarkResponse>(responseBody, PostmarkJson);
            logger.LogInformation("Email accepted by Postmark, MessageID {MessageId}.", result?.MessageID);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send email via Postmark.");
            return false;
        }
    }

    private static async Task<string> ReadTemplateAsync(string? templateName, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(templateName))
            throw new InvalidOperationException("Email has neither BodyHtml nor Template.");

        var templatePath = Path.Combine(AppContext.BaseDirectory, "EmailTemplates", $"{templateName}.html");
        if (!File.Exists(templatePath))
            throw new FileNotFoundException($"Template '{templateName}.html' not found.", templatePath);

        return await File.ReadAllTextAsync(templatePath, cancellationToken);
    }

    private sealed record PostmarkMessage(
        string From,
        string To,
        string? Cc,
        string Subject,
        string HtmlBody,
        string MessageStream,
        List<PostmarkAttachment>? Attachments);

    private sealed record PostmarkAttachment(string Name, byte[] Content, string ContentType);

    private sealed record PostmarkResponse(string? MessageID);
}
