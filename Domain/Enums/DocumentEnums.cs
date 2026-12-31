namespace Domain.Enums;

public enum DocumentAccessLevel
{
    ALL = 0,
    MANAGER = 1,
    ADMIN = 2,
    SUPER_ADMIN = 3
}

public enum DocumentSource
{
    MANUAL = 0,
    SHAREPOINT = 1
}

/// <summary>Language flag of a folder or document. NONE = follow the nearest tagged parent folder.</summary>
public enum DocumentLanguage
{
    NONE = 0,
    VI = 1,
    EN = 2,
    ZH = 3
}

public enum DocumentSyncStatus
{
    RUNNING = 0,
    SUCCESS = 1,
    FAILED = 2
}

public static class DocumentAccessLevelExtensions
{
    public static string GetDisplayLabel(this DocumentAccessLevel level) => level switch
    {
        DocumentAccessLevel.ALL => "Tất cả",
        DocumentAccessLevel.MANAGER => "Quản lý trở lên",
        DocumentAccessLevel.ADMIN => "Quản trị viên (Admin)",
        DocumentAccessLevel.SUPER_ADMIN => "Quản trị cấp cao (SuperAdmin)",
        _ => level.ToString()
    };

    public static bool CanAccess(this DocumentAccessLevel userMaxLevel, DocumentAccessLevel requiredLevel) =>
        (int)userMaxLevel >= (int)requiredLevel;

    public static DocumentAccessLevel[] GetAllowedLevels(this DocumentAccessLevel userMaxLevel) => userMaxLevel switch
    {
        DocumentAccessLevel.SUPER_ADMIN => [DocumentAccessLevel.ALL, DocumentAccessLevel.MANAGER, DocumentAccessLevel.ADMIN, DocumentAccessLevel.SUPER_ADMIN],
        DocumentAccessLevel.ADMIN => [DocumentAccessLevel.ALL, DocumentAccessLevel.MANAGER, DocumentAccessLevel.ADMIN],
        DocumentAccessLevel.MANAGER => [DocumentAccessLevel.ALL, DocumentAccessLevel.MANAGER],
        _ => [DocumentAccessLevel.ALL]
    };
}
