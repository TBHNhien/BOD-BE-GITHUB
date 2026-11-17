using Application.Common.Localization;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace Application.Common.Extensions;

public static class EnumExtensions
{
    public static string GetDescription(this Enum value)
    {
        var field = value.GetType().GetField(value.ToString());

        var attr = field?.GetCustomAttribute<DescriptionAttribute>();
        return attr?.Description ?? value.ToString();
    }

    public static string GetDisplayName(this Enum value)
    {
        var member = value.GetType().GetMember(value.ToString()).FirstOrDefault();

        var attr = member?.GetCustomAttribute<DisplayAttribute>();
        return attr?.GetName() ?? value.ToString();
    }
    
    public static string GetDescriptionFromEnum<T>(this T value)
    {
        if (value == null) return string.Empty;

        var name = value.ToString();
        if (string.IsNullOrEmpty(name)) return string.Empty;

        var field = value.GetType().GetField(name);
        var attr = field?.GetCustomAttributes(typeof(DescriptionAttribute), false)
            .Cast<DescriptionAttribute>()
            .FirstOrDefault();

        return attr?.Description ?? name;
    }
    public static string ToLocalizedString<TEnum>(this TEnum value) where TEnum : Enum
    {
        return L.Get($"{typeof(TEnum).Name}_{value}");
    }
}