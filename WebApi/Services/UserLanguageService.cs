using Application.Interfaces.Services;
using System.Collections.Concurrent;

namespace WebApi.Services;

public class UserLanguageService : IUserLanguageService
{
    private readonly ConcurrentDictionary<string, string> _languages = new();

    public void SetLanguage(string userId, string languageCode)
    {
        _languages[userId] = languageCode;
    }

    public string GetLanguage(string userId)
    {
        return _languages.TryGetValue(userId, out var lang)
            ? lang
            : "vi-VN"; // default
    }

    public void RemoveLanguage(string userId)
    {
        _languages.TryRemove(userId, out _);
    }
}