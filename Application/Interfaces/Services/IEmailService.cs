using Application.Common.Models;

namespace Application.Interfaces.Services;

public interface IEmailService
{
    Task<bool> SendEmailAsync(EmailData emailData, CancellationToken cancellationToken = default);
} 