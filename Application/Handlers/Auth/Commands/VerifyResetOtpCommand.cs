using System.ComponentModel.DataAnnotations;
using Application.Common.Configs;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Enums;
using MediatR;
using Microsoft.Extensions.Options;

namespace Application.Handlers.Auth.Commands;

public class VerifyResetOtpRequest : IRequest<AppResponse<VerifyResetOtpResponse>>
{
    [Required]
    [EmailAddress]
    public required string Email { get; set; }

    [Required]
    [StringLength(4, MinimumLength = 4)]
    public required string OtpCode { get; set; }
}

public class VerifyResetOtpResponse
{
    public required string ResetToken { get; set; }
}

public class VerifyResetOtpCommand(
    IUserRepository userRepository,
    IOtpTokenRepository otpTokenRepository,
    IHelperService helperService,
    IOptions<AppConfig> appConfigOptions
) : IRequestHandler<VerifyResetOtpRequest, AppResponse<VerifyResetOtpResponse>>
{
    private readonly AppConfig _appConfig = appConfigOptions.Value;

    public async Task<AppResponse<VerifyResetOtpResponse>> Handle(
        VerifyResetOtpRequest request, CancellationToken cancellationToken)
    {
        var dbUser = await userRepository.FirstOrDefaultAsync(
            predicate: x => x.Status == UserStatusEnum.Verified
                         && request.Email.Equals(x.Email),
            asNoTracking: true,
            cancellationToken: cancellationToken
        );

        if (dbUser == null) return AppResponse<VerifyResetOtpResponse>.Fail();

        var otpToken = await otpTokenRepository.FirstOrDefaultAsync(
            predicate: x => x.OtpTokenType == OtpTokenTypeEnum.ResetPassword
                         && x.VerifyAccountId == dbUser.Id
                         && x.Code == request.OtpCode,
            asNoTracking: true,
            cancellationToken: cancellationToken
        );

        if (otpToken == null)
            return AppResponse<VerifyResetOtpResponse>.Fail(MessageConstants.User.OtpInvalid);

        if (otpToken.ExpiredAt < DateTime.UtcNow)
            return AppResponse<VerifyResetOtpResponse>.Fail(MessageConstants.User.OtpExpired);

        var resetToken = helperService.GetPublicPhrase(
            _appConfig.SecretKey, otpToken.Id.ToString());

        return AppResponse<VerifyResetOtpResponse>.Success(
            new VerifyResetOtpResponse { ResetToken = resetToken });
    }
}
