using Application.Common.Models;
using OneOf;
using Error = Application.Common.Models.Error;

namespace Application.Interfaces.Services;

public interface IAuthService
{
    ValueTask<OneOf<TokenResult, Error>> LoginAsync(LoginDto model, CancellationToken cancellationToken = default);

    ValueTask<OneOf<TokenResult, Error>> RefreshTokenAsync(string refreshToken,
        CancellationToken cancellationToken = default);
    
    Task<OneOf<bool, Error>> LogoutAsync(string refreshToken, CancellationToken cancellationToken = default);

    /// <summary>Thu hồi mọi refresh token của người dùng; access token đang có hết hạn sau tối đa 30 phút.</summary>
    Task RevokeUserSessionsAsync(ulong userId, CancellationToken cancellationToken = default);
}