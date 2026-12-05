using System.ComponentModel.DataAnnotations;
using Application.Common.Configs;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Auth;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.System;
using Domain.Enums;
using MediatR;
using Microsoft.Extensions.Options;

namespace Application.Handlers.Auth.Commands;

public class ForgotPasswordRequest : IRequest<AppResponse>
{
    [Required]
    [MaxLength(AppConstants.MaxCommonLength)]
    [EmailAddress]
    public required string Email { get; set; }
}

public class ForgotPasswordCommand(
    IUnitOfWork uow,
    IUserRepository userRepository,
    IOtpTokenRepository otpTokenRepository,
    IHelperService helperService,
    IMediator mediator
) : IRequestHandler<ForgotPasswordRequest, AppResponse>
{
    private const int OtpExpireMinutes = 3;
    private const int ResendCooldownSeconds = 60;

    public async Task<AppResponse> Handle(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        var dbUser = await userRepository.FirstOrDefaultAsync(
            predicate: x => x.Status == UserStatusEnum.Verified && request.Email.Equals(x.Email),
            asNoTracking: true,
            cancellationToken: cancellationToken
        );

        if (dbUser == null)
            return AppResponse.Fail(MessageConstants.User.NotFound);

        var oldOtpTokens = await otpTokenRepository.GetAllAsync(
            predicate: x => x.OtpTokenType == OtpTokenTypeEnum.ResetPassword
                            && x.VerifyAccountId == dbUser.Id,
            cancellationToken: cancellationToken
        );

        var existingOtp = oldOtpTokens.MaxBy(x => x.CreatedAt);

        if (existingOtp != null)
        {
            var secondsSinceCreated = existingOtp.CreatedAt.HasValue
                ? (DateTime.UtcNow - existingOtp.CreatedAt.Value).TotalSeconds
                : double.MaxValue;

            if (secondsSinceCreated < ResendCooldownSeconds)
            {
                var remainingSeconds = (int)(ResendCooldownSeconds - secondsSinceCreated);
                return AppResponse.Fail(string.Format(
                    MessageConstants.User.OtpResendCooldown, remainingSeconds));
            }
        }

        var otpCode = helperService.GenerateOtp();

        var otpToken = new OtpToken
        {
            VerifyAccountId = dbUser.Id,
            OtpTokenType = OtpTokenTypeEnum.ResetPassword,
            Code = otpCode,
            ExpiredAt = DateTime.UtcNow.AddMinutes(OtpExpireMinutes)
        };

        var result = await uow.ExecuteInTransactionAsync(async ct =>
            {
                otpTokenRepository.RemoveRange(oldOtpTokens);
                otpTokenRepository.Add(otpToken);
                
                return await otpTokenRepository.SaveChangesAsync(ct);
            },
            cancellationToken: cancellationToken
        );

        if (result <= 0) return AppResponse.Fail();

        await mediator.Publish(new SendResetPasswordEmailRequest
        {
            User = dbUser,
            OtpCode = otpCode,
            ExpireMinutes = OtpExpireMinutes
        }, cancellationToken);

        return AppResponse.Success();
    }
}
