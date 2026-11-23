using System.Security.Claims;
using System.Text.Json;
using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Distributed;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;

namespace WebApi.Endpoints;

public class OpenIddictEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        endpoint.MapPost("/connect/token", OidcTokenAsync)
            .WithTags("OpenIddict");

        endpoint.MapGet("/connect/authorize", AuthorizeAsync)
            .WithTags("OpenIddict");

        return endpoint;
    }

    private static async Task<IResult> OidcTokenAsync(
        HttpContext httpContext,
        IPolicyRepository policyRepository,
        IUserRepository userRepository,
        UserManager<ApplicationUser> userManager,
        IDistributedCache cache,
        CancellationToken cancellationToken)
    {
        var request = httpContext.GetOpenIddictServerRequest()
                      ?? throw new InvalidOperationException("OIDC request not found.");

        if (request.IsPasswordGrantType())
        {
            var normalizedLoginEmail = request.Username?.Trim().ToLowerInvariant();

            var user = await userRepository.FirstOrDefaultAsync(
                predicate: x => x.Email != null && x.Email.ToLower() == normalizedLoginEmail,
                includes:
                [
                    nameof(ApplicationUser.UserRoles),
                    $"{nameof(ApplicationUser.UserRoles)}.{nameof(ApplicationUserRole.Role)}"
                ],
                cancellationToken: cancellationToken
            );

            if (user == null || string.IsNullOrEmpty(request.Password) ||
                !await userManager.CheckPasswordAsync(user, request.Password))
            {
                // OAuth error descriptions use ASCII. AuthService localizes messages for API callers.
                return Results.Json(new OpenIddictResponse
                {
                    Error = OpenIddictConstants.Errors.InvalidGrant,
                    ErrorDescription = "The email or password is incorrect."
                }, statusCode: StatusCodes.Status400BadRequest);
            }

            var identity = new ClaimsIdentity(
                OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                OpenIddictConstants.Claims.Name,
                OpenIddictConstants.Claims.Role);

            identity.AddClaim(OpenIddictConstants.Claims.Subject, user.Id.ToString());
            identity.AddClaim(OpenIddictConstants.Claims.Name, user.UserName ?? "");
            identity.AddClaim(OpenIddictConstants.Claims.Email, user.Email ?? "");

            var roles = await userManager.GetRolesAsync(user);
            foreach (var role in roles)
            {
                identity.AddClaim(OpenIddictConstants.Claims.Role, role);
            }

            foreach (var userRole in user.UserRoles)
            {
                identity.AddClaim(new Claim("role_id", userRole.RoleId.ToString()));

                if (!string.IsNullOrWhiteSpace(userRole.Role?.Code))
                {
                    identity.AddClaim(new Claim("role_code", userRole.Role.Code));
                }
            }

            var policies = await policyRepository.GetAllPoliciesByUserId(user.Id);
            await cache.SetStringAsync(
                $"user_policies:{user.Id}",
                JsonSerializer.Serialize(policies),
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(7) 
                },
                cancellationToken
            );

            identity.SetScopes(
                OpenIddictConstants.Scopes.OpenId,
                OpenIddictConstants.Scopes.Profile,
                OpenIddictConstants.Scopes.Email,
                OpenIddictConstants.Scopes.Roles,
                OpenIddictConstants.Scopes.OfflineAccess
            );
            identity.SetDestinations(GetDestinations);

            return Results.SignIn(
                new ClaimsPrincipal(identity),
                authenticationScheme: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        if (request.IsRefreshTokenGrantType())
        {
            var result = await httpContext.AuthenticateAsync(
                OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);

            if (!result.Succeeded || result.Principal is null)
            {
                return Results.Json(new OpenIddictResponse
                {
                    Error = OpenIddictConstants.Errors.InvalidGrant,
                    ErrorDescription = "The refresh token is no longer valid."
                }, statusCode: StatusCodes.Status400BadRequest);
            }

            return Results.SignIn(
                result.Principal,
                authenticationScheme: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        return Results.Json(new OpenIddictResponse
        {
            Error = OpenIddictConstants.Errors.UnsupportedGrantType,
            ErrorDescription = "The grant type is not supported."
        }, statusCode: StatusCodes.Status400BadRequest);
    }

    private static IResult AuthorizeAsync(HttpContext httpContext)
    {
        var request = httpContext.GetOpenIddictServerRequest()
                      ?? throw new InvalidOperationException("OIDC request not found.");

        if (!httpContext.User.Identity?.IsAuthenticated ?? true)
        {
            return Results.Challenge(
                new AuthenticationProperties(),
                [OpenIddictServerAspNetCoreDefaults.AuthenticationScheme]);
        }

        var userId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var userName = httpContext.User.Identity?.Name;
        var email = httpContext.User.FindFirstValue(ClaimTypes.Email);
        var role = httpContext.User.FindFirstValue(ClaimTypes.Role);

        var identity = new ClaimsIdentity(
            OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
            OpenIddictConstants.Claims.Name,
            OpenIddictConstants.Claims.Role);

        identity.AddClaim(OpenIddictConstants.Claims.Subject, userId ?? "");
        identity.AddClaim(OpenIddictConstants.Claims.Name, userName ?? "");
        identity.AddClaim(OpenIddictConstants.Claims.Email, email ?? "");
        identity.AddClaim(OpenIddictConstants.Claims.Role, role ?? "");

        identity.SetScopes(request.GetScopes());
        identity.SetDestinations(GetDestinations);

        return Results.SignIn(
            new ClaimsPrincipal(identity),
            authenticationScheme: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    private static IEnumerable<string> GetDestinations(Claim claim)
    {
        return claim.Type switch
        {
            OpenIddictConstants.Claims.Subject or OpenIddictConstants.Claims.Name =>
                [OpenIddictConstants.Destinations.AccessToken, OpenIddictConstants.Destinations.IdentityToken],
            OpenIddictConstants.Claims.Email =>
                [OpenIddictConstants.Destinations.AccessToken, OpenIddictConstants.Destinations.IdentityToken],
            OpenIddictConstants.Claims.Role =>
                [OpenIddictConstants.Destinations.AccessToken],
            "role_id" =>
                [OpenIddictConstants.Destinations.AccessToken],
            "role_code" =>
                [OpenIddictConstants.Destinations.AccessToken],
            _ => []
        };
    }
}
