using System.Security.Claims;
using System.Text.Json;
using Application.Common.Helpers;
using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using Infrastructure.Security.Authorization;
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
            await SetAccountClaimsAsync(identity, user, userManager);
            await CachePoliciesAsync(user.Id, policyRepository, cache, cancellationToken);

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

            // The refresh token carries the roles of the last login. The new tokens get the ones the account has now.
            var user = ulong.TryParse(result.Principal.GetClaim(OpenIddictConstants.Claims.Subject), out var userId)
                ? await userRepository.FirstOrDefaultAsync(
                    predicate: x => x.Id == userId,
                    includes: [$"{nameof(ApplicationUser.UserRoles)}.{nameof(ApplicationUserRole.Role)}"],
                    cancellationToken: cancellationToken)
                : null;

            if (user is null || AccountLoginGuard.GetRejectionMessage(user) is not null)
            {
                return Results.Json(new OpenIddictResponse
                {
                    Error = OpenIddictConstants.Errors.InvalidGrant,
                    ErrorDescription = "The account is no longer allowed to sign in."
                }, statusCode: StatusCodes.Status400BadRequest);
            }

            // The other claims stay: OpenIddict keeps the scopes and the authorization of this login in them.
            var identity = new ClaimsIdentity(
                result.Principal.Claims,
                OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                OpenIddictConstants.Claims.Name,
                OpenIddictConstants.Claims.Role);

            await SetAccountClaimsAsync(identity, user, userManager);
            await CachePoliciesAsync(user.Id, policyRepository, cache, cancellationToken);
            identity.SetDestinations(GetDestinations);

            return Results.SignIn(
                new ClaimsPrincipal(identity),
                authenticationScheme: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        return Results.Json(new OpenIddictResponse
        {
            Error = OpenIddictConstants.Errors.UnsupportedGrantType,
            ErrorDescription = "The grant type is not supported."
        }, statusCode: StatusCodes.Status400BadRequest);
    }

    private static async Task SetAccountClaimsAsync(
        ClaimsIdentity identity, ApplicationUser user, UserManager<ApplicationUser> userManager)
    {
        identity.SetClaim(OpenIddictConstants.Claims.Name, user.UserName ?? "");
        identity.SetClaim(OpenIddictConstants.Claims.Email, user.Email ?? "");
        identity.SetClaims(OpenIddictConstants.Claims.Role, [.. await userManager.GetRolesAsync(user)]);
        identity.SetClaims("role_id", [.. user.UserRoles.Select(x => x.RoleId.ToString())]);
        identity.SetClaims("role_code",
            [.. user.UserRoles.Select(x => x.Role?.Code).OfType<string>().Where(x => !string.IsNullOrWhiteSpace(x))]);
    }

    private static async Task CachePoliciesAsync(
        ulong userId, IPolicyRepository policyRepository, IDistributedCache cache, CancellationToken cancellationToken)
    {
        var policies = await policyRepository.GetAllPoliciesByUserId(userId);
        await cache.SetStringAsync(
            UserPolicyCache.KeyFor(userId),
            JsonSerializer.Serialize(policies),
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(7)
            },
            cancellationToken);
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
