using System.Text.Json;
using System.Text.Json.Serialization;

namespace Application.Common.Constants;

public static class AppConstants
{
    public const int DefaultAccessTokenExpiryTime = 1800;
    public const int DefaultRefreshTokenExpiryTime = 604800; 

    public const string DbCsKey = "Default";
    public const string ApiRoutesCacheKey = "ApiRoutes";
    public const string RolesCacheKey = "Roles";
    public const string RoleApiRoutesCacheKey = "RoleApiRoutes";
    public const string HolidayCacheKey = "HolidayUpcomingLastYear";
    public const string VietNamBankCacheKey = "VietNamBank";
    public const string DefaultPassword = "Mebisoft@2026";

    public const string StoragePathName = "storage";
    public const long MaxFileSizeInKiloBytes = 8_192;
    public const string AllowImageExtensions = "jpg,jpeg,png";

    public const int DefaultPageSize = 10;
    public const int MaxPageSize = 100;
    public const int MaxProductQuantity = 1000;
    public const int MaxCommonLength = 64;
    public const int MaxUncommonLength = 256;
    public const int MinPasswordLength = 8;
    public const int MaxDescriptionLength = 1000;

    public const string DateFormat = "yyyy-MM-dd";
    public const string DateTimeFormat = "yyyy-MM-ddTHH:mm:ssZ";
    public const string DateHumanFormat = "dd-MM-yyyy";
    public const string DateTimeHumanFormat = "dd-MM-yyyy HH:mm:ss";

    public const double MaxPositionX = 15;
    public const double MaxPositionY = 15;

    public const int MaxStartYear = 1;
    public const int MaxEndYear = 30;

    public const int MinScheduleLeadMinutes = 30;
    public const int MaxScheduleDaysAhead = 7;

    public static readonly JsonSerializerOptions JsonSerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReferenceHandler = ReferenceHandler.IgnoreCycles,
        WriteIndented = true
    };
}