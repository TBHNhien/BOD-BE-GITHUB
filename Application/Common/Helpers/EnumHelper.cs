namespace Application.Common.Helpers;

public static class EnumHelper
{
    public static T Parse<T>(string value) where T : struct, Enum
    {
        return Enum.TryParse<T>(value, true, out var result)
            ? result
            : throw new ArgumentException($"Invalid enum value: {value}");
    }

    public static IEnumerable<T> GetValues<T>() where T : Enum
    {
        return Enum.GetValues(typeof(T)).Cast<T>();
    }
}