namespace Application.Interfaces.Services;

public interface IAccessTokenBlacklistService
{
    Task AddAsync(string token, DateTime expiresAt);
    Task<bool> ExistsAsync(string token);
}