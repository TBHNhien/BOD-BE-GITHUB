using System.ComponentModel.DataAnnotations;
using System.Net;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.System;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Application.Handlers.Auth.Commands;

public class SocialLoginRequest : IRequest<AppResponse<JwtResponse>>
{
    [Required] public required string FirebaseAccountId { get; set; }
    [Required] public required string SocialNetWork { get; set; }
    [Required] public required string AccessToken { get; set; }
    public string? Email { get; set; }
    public string? Name { get; set; }
    public string? AccessTokenSecret { get; set; }
}

public class SocialLoginCommand(
    IUserRepository userRepository,
    IJwtTokenService jwtTokenService,
    IHelperService helperService
) : IRequestHandler<SocialLoginRequest, AppResponse<JwtResponse>>
{
    public async Task<AppResponse<JwtResponse>> Handle(SocialLoginRequest request, CancellationToken cancellationToken)
    {
        using var httpClient = new HttpClient();

        switch (request.SocialNetWork)
        {
            case "google.com":
                var ggUrl = $"https://oauth2.googleapis.com/tokeninfo?id_token={request.AccessToken}";
                var httpResponse = await httpClient.GetAsync(ggUrl, cancellationToken);
                if (httpResponse.StatusCode != HttpStatusCode.OK) request.Email = string.Empty;

                break;
        }

        if (string.IsNullOrWhiteSpace(request.Email)) return AppResponse<JwtResponse>.Fail();

        var account = await userRepository.FirstOrDefaultAsync(
            predicate: x => x.Email == request.Email,
            cancellationToken: cancellationToken
        );

        if (account == null)
        {
            account = new ApplicationUser
            {
                UserName = request.Email,
                Email = request.Email,
                FirstName = request.Name
            };

            var hasher = new PasswordHasher<ApplicationUser>();
            account.PasswordHash = hasher.HashPassword(account, helperService.GetRandomString());

            userRepository.Add(account);
        }

        var rejectionMessage = AccountLoginGuard.GetRejectionMessage(account);
        if (rejectionMessage != null)
            return AppResponse<JwtResponse>.Fail(rejectionMessage, statusCode: HttpStatusCode.Forbidden);

        account.Status = UserStatusEnum.Verified;
        account.FirebaseAccountUid = request.FirebaseAccountId;
        await userRepository.SaveChangesAsync(cancellationToken);

        var jwtTokenResponse = await jwtTokenService.GetJwtToken(account.Id, cancellationToken);
        return jwtTokenResponse;
    }
}
