using Application.Common.Configs;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.System;
using Domain.Enums;
using Infrastructure.Security.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Abstractions;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

namespace Infrastructure.Security;

public class JwtTokenService(
    IUserRepository userRepository,
    IPolicyRepository policyRepository,
    IJwtRefreshTokenRepository jwtRefreshTokenRepository,
    UserManager<ApplicationUser> userManager,
    IDateTimeService dateTimeService,
    IRefreshTokenCachingService refreshTokenCachingService,
    IDistributedCache distributedCache,
    IOptions<AppConfig> appConfigOptions,
    IOptions<JwtBearerConfig> jwtBearerConfigOptions,
    IOptions<AzureConfig> azureConfigOptions
    ) : IJwtTokenService
{
    private readonly AppConfig _appConfig = appConfigOptions.Value;
    private readonly JwtBearerConfig _jwtBearerConfig = jwtBearerConfigOptions.Value;
    private readonly AzureConfig _azureConfigOptions = azureConfigOptions.Value;

    public async Task<AppResponse<JwtResponse>> GetJwtToken(ulong userId, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user == null) return AppResponse<JwtResponse>.Fail(MessageConstants.Auth.CannotFindUser);
        if (user.Status != UserStatusEnum.Verified) return AppResponse<JwtResponse>.Fail(MessageConstants.Auth.UserDisabled);

        // 1. Chỉ query lấy RoleIds
        var roleIds = (await userRepository.GetAllAsync(
                predicate: x => x.Id == userId,
                includes: [
                    $"{nameof(ApplicationUser.UserRoles)}",
                    $"{nameof(ApplicationUser.UserGroupMembers)}.{nameof(UserGroupMember.UserGroup)}.{nameof(UserGroup.GroupRoles)}"
                ],
                cancellationToken: cancellationToken
            ))
            .SelectMany(x =>
                x.UserGroupMembers
                    .Where(y => y.UserGroup != null)
                    .SelectMany(y => y.UserGroup!.GroupRoles.Select(gr => gr.RoleId))
                    .Concat(x.UserRoles.Select(y => y.RoleId))
            )
            .Distinct()
            .ToList();

        // 2. Nạp Policies vào Cache để PermissionAuthorizationHandler kiểm tra
        var policies = await policyRepository.GetAllPoliciesByUserId(userId);
        await distributedCache.SetStringAsync(
            UserPolicyCache.KeyFor(userId),
            JsonSerializer.Serialize(policies),
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(_jwtBearerConfig.App!.RefreshTokenExpiryTime)
            },
            cancellationToken
        );

        var refreshToken = Guid.NewGuid().ToString();

        // 3. Claims đồng bộ chuẩn với OpenIddict:
        // - Dùng 'sub' để Handler tìm được userId
        // - Add từng 'role_id' để Handler check được SuperAdministrator
        List<Claim> claims =
        [
            new(OpenIddictConstants.Claims.Subject, user.Id.ToString()),
            new(AppClaimTypes.UserId, user.Id.ToString()),
            new(AppClaimTypes.UserName, user.UserName ?? string.Empty),
            new(AppClaimTypes.Email, user.Email ?? string.Empty),
        ];

        foreach (var roleId in roleIds)
        {
            claims.Add(new Claim("role_id", roleId.ToString()));
        }

        var now = dateTimeService.UtcNow;
        var refreshTokenExpires = now.AddSeconds(_jwtBearerConfig.App!.RefreshTokenExpiryTime);
        var accessTokenExpires = now.AddSeconds(_jwtBearerConfig.App!.AccessTokenExpiryTime);

        var jwt = new JwtSecurityToken(
            claims: claims,
            notBefore: now,
            expires: accessTokenExpires,
            issuer: _appConfig.SelfUrl,
            audience: _appConfig.ProjectName,
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_appConfig.SecretKey)),
                SecurityAlgorithms.HmacSha256
            )
        );

        await SaveAndCacheToken(user.Id, refreshToken, refreshTokenExpires, cancellationToken);

        return AppResponse<JwtResponse>.Success(new JwtResponse
        {
            AccessToken = new JwtSecurityTokenHandler().WriteToken(jwt),
            RefreshToken = refreshToken,
            Issued = now,
            RefreshTokenExpireIn = _jwtBearerConfig.App!.RefreshTokenExpiryTime,
            RefreshTokenExpires = refreshTokenExpires,
            AccessTokenExpireIn = _jwtBearerConfig.App!.AccessTokenExpiryTime,
            AccessTokenExpires = accessTokenExpires
        });
    }

    public async Task<AppResponse<string>> VerifyEntraToken(string entraToken, CancellationToken cancellationToken = default)
    {
        var handler = new JwtSecurityTokenHandler();

        var tenantId = _azureConfigOptions?.AzureAd?.TenantId ?? string.Empty;
        var clientId = _azureConfigOptions?.AzureAd?.ClientId ?? string.Empty;

        if (string.IsNullOrEmpty(tenantId) || string.IsNullOrEmpty(clientId))
        {
            return await Task.FromResult(AppResponse<string>.Fail(MessageConstants.Auth.AzureAdNotConfigured));
        }

        var principal = handler.ValidateToken(entraToken, new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,

            ValidIssuers =
            [
                $"https://sts.windows.net/{tenantId}/",
                $"https://login.microsoftonline.com/{tenantId}/v2.0"
            ],
            ValidAudience = $"api://{clientId}",
        }, out var validatedToken);

        var userIdClaim = principal.FindFirstValue("http://schemas.microsoft.com/identity/claims/objectidentifier");

        return await Task.FromResult(AppResponse<string>.Success(userIdClaim, MessageConstants.Auth.TokenIsValid));
    }

    public async Task<AppResponse<JwtResponse>> RefreshJwtToken(string? oldRefreshToken,
        CancellationToken cancellationToken = default)
    {
        var tokenValid = refreshTokenCachingService.IsValidRefreshToken(oldRefreshToken);
        if (!tokenValid) return AppResponse<JwtResponse>.Fail(MessageConstants.Auth.InvalidRefreshToken);

        var jwtRefreshToken = await RevokeRefreshToken(oldRefreshToken, cancellationToken);

        if (jwtRefreshToken == null) return AppResponse<JwtResponse>.Fail(MessageConstants.Auth.InvalidRefreshToken);

        var jwtToken = await GetJwtToken(jwtRefreshToken.UserId, cancellationToken);
        return jwtToken;
    }

    public async Task<JwtRefreshToken?> RevokeRefreshToken(string? refreshToken,
        CancellationToken cancellationToken = default)
    {
        var tokenValid = refreshTokenCachingService.IsValidRefreshToken(refreshToken);
        if (!tokenValid) return null;

        var jwtRevokeToken = await jwtRefreshTokenRepository.FirstOrDefaultAsync(
            predicate: x => x.RefreshToken == refreshToken &&
                 x.Status == JwtRefreshTokenStatusEnum.Active &&
                 x.Expires > dateTimeService.UtcNow,
            orderBy: q => q.OrderByDescending(x => x.Expires),
            cancellationToken: cancellationToken
        );

        if (jwtRevokeToken == null) return null;

        refreshTokenCachingService.AddRefreshTokenToCache(refreshToken, JwtRefreshTokenStatusEnum.Revoked,
            jwtRevokeToken.Expires);
        jwtRevokeToken.Status = JwtRefreshTokenStatusEnum.Revoked;
        await jwtRefreshTokenRepository.SaveChangesAsync(cancellationToken);

        return jwtRevokeToken;
    }

    private async Task SaveAndCacheToken(
        ulong userId, string? refreshToken, DateTime refreshTokenExpires,
        CancellationToken cancellationToken = default
    )
    {
        refreshTokenCachingService.AddRefreshTokenToCache(refreshToken, JwtRefreshTokenStatusEnum.Active,
            refreshTokenExpires);
        jwtRefreshTokenRepository.Add(new JwtRefreshToken
        {
            RefreshToken = refreshToken,
            Status = JwtRefreshTokenStatusEnum.Active,
            Expires = refreshTokenExpires,
            UserId = userId
        });
        await jwtRefreshTokenRepository.SaveChangesAsync(cancellationToken);
    }
}