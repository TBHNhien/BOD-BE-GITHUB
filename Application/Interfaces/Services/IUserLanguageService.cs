namespace Application.Interfaces.Services;

public interface IUserLanguageService
{
    void SetLanguage(string userId, string languageCode);
    string GetLanguage(string userId);
    void RemoveLanguage(string userId);
}