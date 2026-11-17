using Application.Common.Configs;
using Application.Common.Models;
using Application.Handlers.Common;
using Domain.Entities.System;
using Domain.Enums;
using MediatR;
using Microsoft.Extensions.Options;

namespace Application.Handlers.Auth;

public class SendResetPasswordEmailRequest : INotification
{
    public required ApplicationUser User { get; set; }
    public required string OtpCode { get; set; }
    public int ExpireMinutes { get; set; } = 3;
}

public class SendResetPasswordEmailEvent(
    IOptions<AppConfig> appConfigOptions,
    IMediator mediator
) : INotificationHandler<SendResetPasswordEmailRequest>
{
    private readonly AppConfig _appConfig = appConfigOptions.Value;

    public async Task Handle(SendResetPasswordEmailRequest request, CancellationToken cancellationToken)
    {
        var emailData = new EmailData
        {
            ToEmails = [request.User.Email!],
            Subject = "[OTP] MÃ£ xÃ¡c thá»±c Ä‘áº·t láº¡i máº­t kháº©u",
            Template = OtpTokenTypeEnum.ResetPassword.ToString(),
            Data = new Dictionary<string, string>
            {
                ["username"] = request.User.UserName!,
                ["otp"] = request.OtpCode,
                ["expireMinutes"] = request.ExpireMinutes.ToString()
            }
        };

        await mediator.Publish(new EnqueueEmailEventRequest
        {
            EmailData = emailData
        }, cancellationToken);
    }
}