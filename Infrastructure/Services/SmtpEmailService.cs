using System.Net;
using System.Net.Mail;
using Application.Common.Configs;
using Application.Common.Models;
using Application.Interfaces.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services;

public class SmtpEmailService(
    IOptions<MailConfig> mailConfigOptions,
    ILogger<SmtpEmailService> logger
) : IEmailService
{
    private readonly MailConfig _mailConfig = mailConfigOptions.Value;

    public async Task<bool> SendEmailAsync(EmailData emailData, CancellationToken cancellationToken = default)
    {
        try
        {
            var fromEmail = emailData.FromEmail ?? _mailConfig.SenderEmail;
            var senderName = _mailConfig.SenderName;

            logger.LogDebug("Sending email from {FromEmail} via SMTP ({Host}:{Port}).", fromEmail, _mailConfig.Host, _mailConfig.Port);

            string templateName = emailData.Template ?? "Raw";
            string templatePath = Path.Combine(AppContext.BaseDirectory, "EmailTemplates", $"{templateName}.html");

            if (!File.Exists(templatePath))
            {
                logger.LogError("Template file not found at this path: {Path}", templatePath);
                throw new FileNotFoundException($"Template '{templateName}.html' not found.", templatePath);
            }

            var bodyHtml = emailData.BodyHtml ?? await File.ReadAllTextAsync(templatePath, cancellationToken);

            foreach (var kv in emailData.Data)
                bodyHtml = bodyHtml.Replace($"{{{{{kv.Key}}}}}", kv.Value ?? string.Empty);

            using var message = new MailMessage();
            message.From = new MailAddress(fromEmail, senderName);
            message.Subject = emailData.Subject;
            message.Body = bodyHtml;
            message.IsBodyHtml = true;

            foreach (var to in emailData.ToEmails)
            {
                message.To.Add(to);
            }

            foreach (var cc in emailData.CcEmails)
            {
                message.CC.Add(cc);
            }

            foreach (var attachment in emailData.Attachments)
            {
                message.Attachments.Add(new Attachment(new MemoryStream(attachment.Content), attachment.FileName, attachment.ContentType));
            }

            using var client = new SmtpClient(_mailConfig.Host, _mailConfig.Port)
            {
                Credentials = new NetworkCredential(_mailConfig.Username, _mailConfig.Password),
                EnableSsl = true // Use SSL/TLS, Mailtrap supports TLS
            };

            await client.SendMailAsync(message, cancellationToken);

            logger.LogInformation("Email sent successfully via SMTP.");
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send email via SMTP.");
            return false;
        }
    }
}
