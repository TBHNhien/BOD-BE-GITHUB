using Application.Common.Models;
using Domain.Entities.System;

namespace Application.Interfaces.Services;

public interface IJwtTokenService
{
    public Task<AppResponse<JwtResponse>> GetJwtToken(ulong userId, CancellationToken cancellationToken = default);
    public Task<AppResponse<string>> VerifyEntraToken(string entraToken, CancellationToken cancellationToken = default);

    public Task<AppResponse<JwtResponse>> RefreshJwtToken(
        string? oldRefreshToken,
        CancellationToken cancellationToken = default
    );

    public Task<JwtRefreshToken?> RevokeRefreshToken(string? refreshToken, CancellationToken cancellationToken = default);
}