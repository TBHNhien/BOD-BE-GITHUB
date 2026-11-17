using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using Application.Common.Constants;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.System;
using MediatR;

namespace Application.Handlers.Auth.Commands;

public class RefreshTokenRequest : IRequest<AppResponse<JwtResponse>>
{
    [Required] public required string? RefreshToken { get; set; }
}

public class RefreshTokenCommand(
    IAuthService authService,
    IUserRepository userRepository
) : IRequestHandler<RefreshTokenRequest, AppResponse<JwtResponse>>
{
    public async Task<AppResponse<JwtResponse>> Handle(
        RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authService.RefreshTokenAsync(
            request.RefreshToken ?? string.Empty,
            cancellationToken);

        if (result.IsT0)
        {
            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.AsT0.AccessToken);
            if (!ulong.TryParse(jwt.Subject, out var userId))
                return AppResponse<JwtResponse>.Fail(MessageConstants.Auth.InvalidToken,
                    statusCode: HttpStatusCode.Unauthorized);

            var user = await userRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == userId,
                cancellationToken: cancellationToken);

            if (user == null)
                return AppResponse<JwtResponse>.Fail(MessageConstants.Auth.CannotFindUser,
                    statusCode: HttpStatusCode.Unauthorized);

            var rejectionMessage = AccountLoginGuard.GetRejectionMessage(user);
            if (rejectionMessage != null)
                return AppResponse<JwtResponse>.Fail(rejectionMessage, statusCode: HttpStatusCode.Forbidden);
        }

        return result.Match<AppResponse<JwtResponse>>(
            token => new AppResponse<JwtResponse>
            {
                Result = true,
                Data = new JwtResponse
                {
                    AccessToken = token.AccessToken,
                    RefreshToken = token.RefreshToken,
                    AccessTokenExpireIn = token.ExpiresIn,
                    AccessTokenExpires = DateTime.UtcNow.AddSeconds(token.ExpiresIn),

                    // sync config
                    RefreshTokenExpireIn = 604800,
                    RefreshTokenExpires = DateTime.UtcNow.AddDays(7)
                }
            },
            error => new AppResponse<JwtResponse>
            {
                Result = false,
                StatusCode = 401,
                Message = error.Description
            }
        );
    }
}
