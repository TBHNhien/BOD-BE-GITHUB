using Application.Common.Models;
using Application.Interfaces.Services;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace Application.Consumers.Queue;

public class EmailConsumer(
    ILogger<EmailConsumer> logger,
    IEmailService emailService
) : IConsumer<EmailData>
{
    public async Task Consume(ConsumeContext<EmailData> context)
    {
        var toEmails = context.Message.ToEmails ?? [];

        logger.LogInformation("Processing email sending: {To}", string.Join(", ", toEmails));

        if (toEmails.Count == 0)
        {
            logger.LogWarning("EmailConsumer: ToEmails is null or empty, skip.");
            return;
        }

        var success = await emailService.SendEmailAsync(context.Message, context.CancellationToken);

        if (!success)
            throw new Exception("Email sent failed, will try again...");

        logger.LogInformation("Email sent successfully!");
    }
}