using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Text.Json;
using Application.Common.Configs;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Services;
using IdentityModel;
using IdentityModel.Client;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OneOf;
using OpenIddict.Abstractions;

namespace Infrastructure.Services;

public class AuthService(
    IHttpClientFactory httpClientFactory,
    IOptions<OpenIddictConfig> clientConfig,
    IHttpContextAccessor contextAccessor,
    IAccessTokenBlacklistService accessTokenBlacklistService,
    IConfiguration configuration,
    IOpenIddictTokenManager tokenManager,
    ILogger<AuthService> logger) : IAuthService
{
    private readonly HttpClient _httpClient = httpClientFactory.CreateClient("IdentityServerClient");
    private readonly Clients _client = clientConfig.Value.Clients;
    private readonly IHttpContextAccessor _contextAccessor = contextAccessor;
    private readonly ILogger<AuthService> _logger = logger;
    private readonly IAccessTokenBlacklistService _blacklistService = accessTokenBlacklistService;
    private readonly string _tokenEndpoint = configuration["Jwt:TokenEndpoint"]!;

    // ===============================
    // 🔹 CORE METHOD
    // ===============================
    private async ValueTask<OneOf<TokenResult, Error>> RequestTokenAsync(string grantType, Dictionary<string, string> parameters, CancellationToken cancellationToken)
    {
        if (grantType != OidcConstants.GrantTypes.RefreshToken)
        {
            parameters.TryAdd("scope", _client.CoreClient.Scope);
        }

        var request = new TokenRequest
        {
            Address = _tokenEndpoint,
            GrantType = grantType,
            ClientId = _client.CoreClient.ClientId,
            ClientSecret = _client.CoreClient.ClientSecret,
            Parameters = new Parameters(parameters)
        };

        var userAgent = _contextAccessor.HttpContext?.Request.Headers["User-Agent"].ToString()
                        ?? "Internal-Service";

        request.Headers.TryAddWithoutValidation("User-Agent", userAgent);
        
        var language = _contextAccessor.HttpContext?.Request.Headers["Accept-Language"].ToString();

        if (!string.IsNullOrWhiteSpace(language))
        {
            request.Headers.TryAddWithoutValidation("Accept-Language", language);
        }

        try
        {
            var response = await _httpClient.RequestTokenAsync(request, cancellationToken);

            if (response.IsError)
            {
                _logger.LogWarning("Auth error: {Error} - {Description}",
                    response.Error,
                    response.ErrorDescription);

                var error = string.IsNullOrWhiteSpace(response.Error)
                    ? "AUTH_FAILED"
                    : response.Error;

                return new Error(error, GetTokenErrorMessage(grantType, response));
            }

            return new TokenResult(
                response.AccessToken ?? string.Empty,
                response.RefreshToken ?? string.Empty,
                response.ExpiresIn
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Cannot connect to Identity Server");

            return new Error("SERVER_ERROR", MessageConstants.Auth.IdentityServerUnavailable);
        }
    }

    private static string GetTokenErrorMessage(string grantType, TokenResponse response)
    {
        if (response.Error == OidcConstants.TokenErrors.InvalidGrant)
        {
            return grantType == OidcConstants.GrantTypes.RefreshToken
                ? MessageConstants.Auth.InvalidRefreshToken
                : MessageConstants.User.InvalidEmailorPassword;
        }

        if (response.Error == OidcConstants.TokenErrors.UnsupportedGrantType)
        {
            return MessageConstants.Auth.UnsupportedGrantType;
        }

        if (grantType == OidcConstants.GrantTypes.Password &&
            response.HttpStatusCode == HttpStatusCode.BadRequest &&
            response.Json is { ValueKind: JsonValueKind.Object } json &&
            !json.TryGetProperty("error", out _) &&
            json.TryGetProperty("error_description", out _))
        {
            return MessageConstants.User.InvalidEmailorPassword;
        }

        return MessageConstants.User.AuthenticationFailed;
    }

    // ===============================
    // 🔹 LOGIN (USERNAME)
    // ===============================
    public async ValueTask<OneOf<TokenResult, Error>> LoginAsync(LoginDto model, CancellationToken cancellationToken = default)
    {
        var parameters = new Dictionary<string, string>
        {
            { "username", model.Email.Trim() },
            { "password", model.Password }
        };

        return await RequestTokenAsync(
            OidcConstants.GrantTypes.Password,
            parameters,
            cancellationToken
        );
    }

    // ===============================
    // 🔹 REFRESH TOKEN
    // ===============================
    public async ValueTask<OneOf<TokenResult, Error>> RefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var parameters = new Dictionary<string, string>
        {
            { "refresh_token", refreshToken }
        };

        return await RequestTokenAsync(
            OidcConstants.GrantTypes.RefreshToken,
            parameters,
            cancellationToken
        );
    }

    public async Task RevokeUserSessionsAsync(ulong userId, CancellationToken cancellationToken = default)
    {
        await tokenManager.RevokeBySubjectAsync(userId.ToString(), cancellationToken);
    }

    public async Task<OneOf<bool, Error>> LogoutAsync(
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        var request = new TokenRevocationRequest
        {
            Address = _tokenEndpoint.Replace("/token", "/revocation"),
            ClientId = _client.CoreClient.ClientId,
            ClientSecret = _client.CoreClient.ClientSecret,
            Token = refreshToken,
            TokenTypeHint = "refresh_token"
        };

        var response = await _httpClient.RevokeTokenAsync(request, cancellationToken);

        if (response.IsError)
        {
            _logger.LogWarning("Revoke failed: {Error}", response.Error);
            return new Error("REVOKE_FAILED", MessageConstants.Auth.LogoutFailed);
        }

        var httpContext = _contextAccessor.HttpContext;
        var authHeader = httpContext?.Request.Headers["Authorization"].ToString();

        if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer "))
        {
            var accessToken = authHeader.Replace("Bearer ", "");

            var handler = new JwtSecurityTokenHandler();
            var jwt = handler.ReadJwtToken(accessToken);

            var expires = jwt.ValidTo;

            await _blacklistService.AddAsync(accessToken, expires);
        }

        return true;
    }
}
