using System.ComponentModel.DataAnnotations;
using Application.Common.Configs;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.System;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Application.Handlers.Auth.Commands;

public class ResetPasswordRequest : IRequest<AppResponse>
{
    [Required] public required string ResetToken { get; set; }

    [Required]
    [MinLength(AppConstants.MinPasswordLength)]
    [MaxLength(AppConstants.MaxCommonLength)]
    public required string NewPassword { get; set; }

    [Required]
    [Compare(nameof(NewPassword))]
    public required string ConfirmPassword { get; set; }
}

public class ResetPasswordCommand(
    IUnitOfWork uow,
    IUserRepository userRepository,
    IOtpTokenRepository otpTokenRepository,
    IHelperService helperService,
    IOptions<AppConfig> appConfigOptions
) : IRequestHandler<ResetPasswordRequest, AppResponse>
{
    private readonly AppConfig _appConfig = appConfigOptions.Value;

    public async Task<AppResponse> Handle(
        ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var otpTokenIdStr = helperService.DecodePublicPhrase(
            _appConfig.SecretKey, request.ResetToken);

        if (!ulong.TryParse(otpTokenIdStr, out var otpTokenId))
            return AppResponse.Fail(MessageConstants.User.ResetTokenInvalid);

        var otpToken = await otpTokenRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == otpTokenId
                            && x.OtpTokenType == OtpTokenTypeEnum.ResetPassword,
            cancellationToken: cancellationToken
        );

        if (otpToken == null)
            return AppResponse.Fail(MessageConstants.User.ResetTokenInvalid);

        if (otpToken.ExpiredAt < DateTime.UtcNow)
            return AppResponse.Fail(MessageConstants.User.OtpExpired);

        var dbUser = await userRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == otpToken.VerifyAccountId
                            && x.Status == UserStatusEnum.Verified,
            cancellationToken: cancellationToken
        );

        if (dbUser == null) return AppResponse.Fail();

        var hasher = new PasswordHasher<ApplicationUser>();
        dbUser.PasswordHash = hasher.HashPassword(dbUser, request.NewPassword);

        var result = await uow.ExecuteInTransactionAsync(
            async ct =>
            {
                userRepository.Update(dbUser);
                otpTokenRepository.Remove(otpToken);
                return await userRepository.SaveChangesAsync(ct);
            },
            cancellationToken: cancellationToken
        );

        return result >= 0 ? AppResponse.Success() : AppResponse.Fail();
    }
}
