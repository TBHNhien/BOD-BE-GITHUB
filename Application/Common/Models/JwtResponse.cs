namespace Application.Common.Models;

public class JwtResponse
{
    public string? AccessToken { get; set; }
    public string? RefreshToken { get; set; }
    public DateTime Issued { get; set; }
    public int RefreshTokenExpireIn { get; set; }
    public DateTime RefreshTokenExpires { get; set; }
    public int AccessTokenExpireIn { get; set; }
    public DateTime AccessTokenExpires { get; set; }
}