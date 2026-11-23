namespace Application.Common.Constants;

public static class AuditLogConstants
{
    /// <summary>
    /// Audit logs older than this are removed by RemoveAuditLogCarryJob.
    /// </summary>
    public const int RetentionMonths = 2;

    public const string MaskedValue = "******";
    public const int MaxIpAddressLength = 64;
    public const int MaxUserAgentLength = 512;

    public static class Actions
    {
        public const string Create = "Create";
        public const string Update = "Update";
        public const string Delete = "Delete";
        public const string Login = "Login";
        public const string LoginFailed = "LoginFailed";
        public const string Logout = "Logout";

        public static readonly string[] All = [Create, Update, Delete, Login, LoginFailed, Logout];
        public static readonly string[] Auth = [Login, LoginFailed, Logout];
        public static readonly string[] Data = [Create, Update, Delete];
    }

    public static class Categories
    {
        public const string All = "all";
        public const string Auth = "auth";
        public const string Data = "data";

        public static readonly string[] Valid = [All, Auth, Data];
    }

    public static class Fields
    {
        public const string Email = "Email";
        public const string Reason = "Reason";
    }

    /// <summary>Table name used for authentication events.</summary>
    public const string AuthEntityTable = "ApplicationUser";
}
