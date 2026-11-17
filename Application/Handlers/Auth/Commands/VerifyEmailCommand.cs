using System.ComponentModel.DataAnnotations;
using System.Net;
using Application.Common.Configs;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.System;
using Domain.Enums;
using MediatR;
using Microsoft.Extensions.Options;

namespace Application.Handlers.Auth.Commands;

public class VerifyEmailRequest : IRequest<AppResponse>
{
    [Required] public required string VerifyToken { get; set; }
}

public class VerifyEmailCommand(
    IOtpTokenRepository otpTokenRepository,
    IUserRepository userRepository,
    IOptions<AppConfig> appConfigOptions,
    IHelperService helperService,
    IDateTimeService dateTimeService
) : IRequestHandler<VerifyEmailRequest, AppResponse>
{
    private readonly AppConfig _appConfig = appConfigOptions.Value;

    public async Task<AppResponse> Handle(VerifyEmailRequest request, CancellationToken cancellationToken)
    {
        ulong.TryParse(request.VerifyToken[64..], out var otpTokenId);
        var recheckToken = helperService.GetPublicPhrase(_appConfig.SecretKey, otpTokenId.ToString());
        if (!string.Equals(request.VerifyToken, recheckToken)) return AppResponse.Fail();

        var isTokenExpiredCase = false;
        ApplicationUser? notVerifiedAccount = null;

        var hourBefore = dateTimeService.UtcNow.AddHours(-1);
        var otpToken = await otpTokenRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == otpTokenId && x.OtpTokenType == OtpTokenTypeEnum.VerifyEmail,
            asNoTracking: true,
            cancellationToken: cancellationToken
        );
        var result = otpToken != null;
        if (result)
        {
            notVerifiedAccount = await userRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == otpToken!.VerifyAccountId && x.Status == UserStatusEnum.NotVerified,
                cancellationToken: cancellationToken
            );
            result &= notVerifiedAccount != null;
            if (result)
            {
                isTokenExpiredCase = otpToken!.CreatedAt < hourBefore;
                if (!isTokenExpiredCase) notVerifiedAccount!.Status = UserStatusEnum.Verified;
                await userRepository.SaveChangesAsync(cancellationToken);
            }
        }

        var oldOtpTokens = await otpTokenRepository.GetAllAsync(
            predicate: x =>
                x.Id == otpTokenId ||
                (
                    otpToken != null &&
                    x.OtpTokenType == OtpTokenTypeEnum.VerifyEmail &&
                    x.VerifyAccountId == otpToken.VerifyAccountId
                ),
            cancellationToken: cancellationToken
        );
        otpTokenRepository.RemoveRange(oldOtpTokens);

        await otpTokenRepository.SaveChangesAsync(cancellationToken);

        // if (isTokenExpiredCase && notVerifiedAccount != null)
        //     // Expire token case -> resend verification email again
        //     await mediator.Publish(new SendVerificationEmailRequest
        //     {
        //         User = notVerifiedAccount
        //     }, cancellationToken);

        return result
            ? AppResponse.Success()
            : AppResponse.Fail(
                statusCode: isTokenExpiredCase
                    ? HttpStatusCode.Unauthorized
                    : HttpStatusCode.BadRequest
            );
    }
}
