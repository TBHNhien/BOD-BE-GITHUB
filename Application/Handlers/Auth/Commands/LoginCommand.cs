using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using Application.Common.Configs;
using Application.Common.Constants;
using Application.Common.Extensions;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.System;
using MediatR;
using Microsoft.Extensions.Options;

namespace Application.Handlers.Auth.Commands;

public class LoginRequest : IRequest<AppResponse<LoginResponse>>
{
    [Required]
    [EmailAddress]
    [MaxLength(CredentialValidationExtensions.MaxEmailLength)]
    public required string Email { get; set => field = value?.Trim()!; }

    [Required]
    [MinLength(CredentialValidationExtensions.MinPasswordLength)]
    [MaxLength(CredentialValidationExtensions.MaxPasswordLength)]
    public required string Password { get; set; }
}

public class LoginResponse
{
    public JwtResponse? TokenModel { get; set; }
    public ulong UserId { get; set; }
    public string? Username { get; set; }
    public string? Email { get; set; }
    public required string AllowedRole { get; set; }
}

public class LoginCommand(
    IAuthService authService,
    IUserRepository userRepository,
    IRoleRepository roleRepository,
    IDateTimeService dateTimeService,
    IOptions<JwtBearerConfig> jwtBearerConfigOptions
) : IRequestHandler<LoginRequest, AppResponse<LoginResponse>>
{
    private readonly JwtBearerConfig _jwtBearerConfig = jwtBearerConfigOptions.Value;
    
    public async Task<AppResponse<LoginResponse>> Handle(LoginRequest request, CancellationToken cancellationToken)
    {
        var tokenResult = await authService.LoginAsync(
            new LoginDto
            {
                Email = request.Email,
                Password = request.Password
            },
            cancellationToken
        );

        if (tokenResult.IsT1)
        {
            var error = tokenResult.AsT1;
            return AppResponse<LoginResponse>.Fail(error.Description);
        }

        var token = tokenResult.AsT0;

        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(token.AccessToken);

        var userIdClaim = jwt.Claims.FirstOrDefault(x => x.Type == "sub")?.Value;

        if (userIdClaim == null)
            return AppResponse<LoginResponse>.Fail(MessageConstants.Auth.InvalidToken);

        var userId = ulong.Parse(userIdClaim);

        var user = await userRepository.FirstOrDefaultAsync(
            x => x.Id == userId,
            [nameof(ApplicationUser.UserRoles)],
            cancellationToken: cancellationToken
        );

        if (user == null)
            return AppResponse<LoginResponse>.Fail(MessageConstants.User.NotFound);

        var rejectionMessage = AccountLoginGuard.GetRejectionMessage(user);
        if (rejectionMessage != null)
            return AppResponse<LoginResponse>.Fail(rejectionMessage, statusCode: HttpStatusCode.Forbidden);

        user.LastLogin = dateTimeService.UtcNow;
        userRepository.Update(user);
        await userRepository.SaveChangesAsync(cancellationToken);

        var roleId = user.UserRoles.FirstOrDefault()?.RoleId;

        var role = await roleRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == roleId,
            cancellationToken: cancellationToken
        );

        var roleName = role?.Name ?? "";

        return AppResponse<LoginResponse>.Success(new LoginResponse
        {
            TokenModel = new JwtResponse
            {
                AccessToken = token.AccessToken,
                RefreshToken = token.RefreshToken,
                RefreshTokenExpireIn = _jwtBearerConfig.App!.RefreshTokenExpiryTime,
                RefreshTokenExpires = dateTimeService.UtcNow.AddSeconds(_jwtBearerConfig.App!.RefreshTokenExpiryTime),
                AccessTokenExpireIn = token.ExpiresIn,
                AccessTokenExpires = DateTime.UtcNow.AddSeconds(token.ExpiresIn)
            },
            UserId = user.Id,
            Username = user.UserName,
            Email = user.Email,
            AllowedRole = roleName
        });
    }
}
