using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Application.Common.Configs;
using Application.Interfaces.Services.Mcp;
using Domain.Enums;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Infrastructure.Services.Mcp;

public sealed class McpTokenService(IOptions<AppConfig> appConfigOptions) : IMcpTokenService
{
    private const string McpAudience = "bod-mcp";
    private const string McpIssuer = "bod-api";
    private const string McpScope = "mcp:read";
    private const string AccessLevelClaim = "mcp_access_level";
    private const string SuperAdminClaim = "is_super_admin";

    private static readonly TimeSpan DefaultMcpTokenLifetime = TimeSpan.FromSeconds(120);
    private static readonly TimeSpan DefaultDownloadTokenLifetime = TimeSpan.FromSeconds(180);

    private readonly byte[] _signingKeyBytes = DeriveKeyBytes(appConfigOptions.Value.SecretKey);

    public string CreateMcpAccessToken(
        ulong userId,
        IReadOnlyCollection<ulong> roleIds,
        bool isSuperAdministrator,
        DocumentAccessLevel maxAccessLevel,
        TimeSpan? lifetime = null)
    {
        var now = DateTime.UtcNow;
        var expires = now.Add(lifetime ?? DefaultMcpTokenLifetime);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new("scope", McpScope),
            new(SuperAdminClaim, isSuperAdministrator ? "true" : "false"),
            new(AccessLevelClaim, maxAccessLevel.ToString())
        };

        foreach (var roleId in roleIds.Distinct())
            claims.Add(new("role_id", roleId.ToString()));

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(_signingKeyBytes),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: McpIssuer,
            audience: McpAudience,
            claims: claims,
            notBefore: now.AddSeconds(-5),
            expires: expires,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public McpTokenPrincipal? ValidateMcpAccessToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;

        try
        {
            var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
            var parameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = McpIssuer,
                ValidateAudience = true,
                ValidAudience = McpAudience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(_signingKeyBytes),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(15)
            };

            var principal = handler.ValidateToken(token.Trim(), parameters, out _);
            var scope = principal.FindFirst("scope")?.Value;
            if (!string.Equals(scope, McpScope, StringComparison.Ordinal))
                return null;

            var sub = principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                ?? principal.FindFirst("sub")?.Value;
            if (!ulong.TryParse(sub, out var userId) || userId == 0)
                return null;

            var isSuperAdmin =
                string.Equals(principal.FindFirst(SuperAdminClaim)?.Value, "true", StringComparison.OrdinalIgnoreCase) ||
                principal.FindAll("role_id")
                    .Any(c => ulong.TryParse(c.Value, out var roleId) && roleId == (ulong)AppRoleEnum.SuperAdministrator);

            var maxAccessLevel = Enum.TryParse<DocumentAccessLevel>(
                principal.FindFirst(AccessLevelClaim)?.Value, ignoreCase: true, out var parsedLevel)
                ? parsedLevel
                : isSuperAdmin ? DocumentAccessLevel.SUPER_ADMIN : DocumentAccessLevel.ALL;

            return new McpTokenPrincipal(userId, isSuperAdmin, maxAccessLevel);
        }
        catch
        {
            return null;
        }
    }

    public string CreateFileDownloadToken(
        ulong userId,
        string source,
        ulong documentId,
        TimeSpan? lifetime = null)
    {
        var expiresAt = DateTimeOffset.UtcNow.Add(lifetime ?? DefaultDownloadTokenLifetime);
        var payload = new DownloadPayload(userId, source.Trim().ToLowerInvariant(), documentId, expiresAt.ToUnixTimeSeconds());
        var payloadBytes = JsonSerializer.SerializeToUtf8Bytes(payload);
        var payloadPart = WebEncoders.Base64UrlEncode(payloadBytes);
        var signatureBytes = ComputeHmac(payloadPart);
        var signaturePart = WebEncoders.Base64UrlEncode(signatureBytes);
        return $"{payloadPart}.{signaturePart}";
    }

    public McpFileDownloadTicket? ValidateFileDownloadToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;

        var parts = token.Trim().Split('.');
        if (parts.Length != 2)
            return null;

        try
        {
            var expectedSig = ComputeHmac(parts[0]);
            var actualSig = WebEncoders.Base64UrlDecode(parts[1]);
            if (actualSig.Length != expectedSig.Length || !CryptographicOperations.FixedTimeEquals(actualSig, expectedSig))
                return null;

            var payloadBytes = WebEncoders.Base64UrlDecode(parts[0]);
            var payload = JsonSerializer.Deserialize<DownloadPayload>(payloadBytes);
            if (payload is null || payload.UserId == 0 || payload.DocumentId == 0 || string.IsNullOrWhiteSpace(payload.Source))
                return null;

            var expiresAt = DateTimeOffset.FromUnixTimeSeconds(payload.Exp);
            if (expiresAt <= DateTimeOffset.UtcNow)
                return null;

            return new McpFileDownloadTicket(payload.UserId, payload.Source, payload.DocumentId, expiresAt);
        }
        catch
        {
            return null;
        }
    }

    private byte[] ComputeHmac(string payloadPart)
    {
        using var hmac = new HMACSHA256(_signingKeyBytes);
        return hmac.ComputeHash(Encoding.UTF8.GetBytes($"bod-mcp-download:{payloadPart}"));
    }

    private static byte[] DeriveKeyBytes(string secretKey)
    {
        // Derive a fixed 256-bit domain-separated key from AppConfig:SecretKey for MCP tokens.
        return SHA256.HashData(Encoding.UTF8.GetBytes($"bod-mcp-v1:{secretKey}"));
    }

    private sealed record DownloadPayload(ulong UserId, string Source, ulong DocumentId, long Exp);
}
