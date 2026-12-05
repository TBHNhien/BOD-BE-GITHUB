using System.ComponentModel.DataAnnotations;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Auth.Commands;

public class ResendVerificationEmailRequest : IRequest<AppResponse>
{
    [Required]
    [MaxLength(AppConstants.MaxCommonLength)]
    [EmailAddress]
    public required string Email { get; set; }
}

public class ResendVerificationEmailCommand(
    IUserRepository userRepository,
    IOtpTokenRepository otpTokenRepository
) : IRequestHandler<ResendVerificationEmailRequest, AppResponse>
{
    public async Task<AppResponse> Handle(
        ResendVerificationEmailRequest request, CancellationToken cancellationToken
    )
    {
        var dbUser = await userRepository.FirstOrDefaultAsync(
            predicate: x => x.Status == UserStatusEnum.NotVerified && request.Email.Equals(x.Email),
            asNoTracking: true,
            cancellationToken: cancellationToken
        );

        if (dbUser == null) return AppResponse.Fail();

        var oldOtpTokens = await otpTokenRepository.GetAllAsync(
            predicate: x => x.OtpTokenType == OtpTokenTypeEnum.VerifyEmail && x.VerifyAccountId == dbUser.Id,
            cancellationToken: cancellationToken
        );
        otpTokenRepository.RemoveRange(oldOtpTokens);

        await otpTokenRepository.SaveChangesAsync(cancellationToken);

        // await mediator.Publish(new SendVerificationEmailRequest
        // {
        //     User = dbUser
        // }, cancellationToken);

        return AppResponse.Success();
    }
}
