using Application.Common.Models;
using Application.Interfaces.Services;
using Azure.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Graph;
using Microsoft.Graph.Models;
using Microsoft.Graph.Users.Item.SendMail;
public class GraphEmailService(
    IConfiguration configuration,
    ILogger<GraphEmailService> logger
) : IEmailService
{
    public async Task<bool> SendEmailAsync(EmailData emailData, CancellationToken cancellationToken = default)
    {
        try
        {
            var clientId = configuration["AzureConfig:AzureAd:ClientId"];
            var tenantId = configuration["AzureConfig:AzureAd:TenantId"];
            var clientSecret = configuration["AzureConfig:AzureAd:ClientSecret"];
            var senderEmail = configuration["AzureConfig:AzureAd:SenderEmail"];

            var fromEmail = emailData.FromEmail ?? senderEmail;
            logger.LogInformation("--- DEBUG: Send Email from: {FromEmail} ---", fromEmail);
            var credential = new ClientSecretCredential(tenantId, clientId, clientSecret);
            var graphClient = new GraphServiceClient(credential);

            string templateName = emailData.Template ?? "Raw";
            string templatePath = Path.Combine(AppContext.BaseDirectory, "EmailTemplates", $"{templateName}.html");

            if (!File.Exists(templatePath))
            {
                logger.LogError("Template file not found at this path: {Path}", templatePath);
                throw new FileNotFoundException($"Template '{templateName}.html' not found.", templatePath);
            }

            var body = emailData.BodyHtml ?? await File.ReadAllTextAsync(templatePath, cancellationToken);

            foreach (var kv in emailData.Data)
                body = body.Replace($"{{{{{kv.Key}}}}}", kv.Value ?? string.Empty);

            var message = new Message
            {
                Subject = emailData.Subject,
                Body = new ItemBody { Content = body, ContentType = BodyType.Html },
                ToRecipients = emailData.ToEmails.Select(e => new Recipient
                {
                    EmailAddress = new EmailAddress { Address = e }
                }).ToList(),
                CcRecipients = emailData.CcEmails.Select(e => new Recipient
                {
                    EmailAddress = new EmailAddress { Address = e }
                }).ToList()
            };

            await graphClient.Users[fromEmail]
                             .SendMail
                             .PostAsync(new SendMailPostRequestBody { Message = message },
                                        cancellationToken: cancellationToken);

            logger.LogInformation("Email sent successfully via Graph API.");
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send email via Graph API.");
            return false;
        }
    }
}