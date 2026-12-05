namespace Application.Common.Models;

public class TokenResult
{
    public string AccessToken { get; }
    public string RefreshToken { get; }
    public int ExpiresIn { get; }

    public TokenResult(string accessToken, string refreshToken, int expiresIn)
    {
        AccessToken = accessToken;
        RefreshToken = refreshToken;
        ExpiresIn = expiresIn;
    }
}