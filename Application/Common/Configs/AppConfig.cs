namespace Application.Common.Configs;

public class AppConfig
{
    public required string SecretKey { get; set; }
    public required string RootUserPassword { get; set; }
    public string? ProjectName { get; set; }
    public string? SelfUrl { get; set; }
    public string? FrontendBaseUrl { get; set; }
    public required string DataFolderPath { get; set; }
    public string? ProjectDocumentsPath { get; set; }
    public string? AccountingDocumentsPath { get; set; }
    public string? CompanyDocumentsPath { get; set; }
    public string? ProductDocumentsPath { get; set; }
    public string? AopDocumentsPath { get; set; }
    public string? AiChatImagesPath { get; set; }
    public required string BackupDbPath { get; set; }
    public required List<string> BackupDbToEmails { get; set; }
    public string? Default_URL_Email { get; set; }
    public string? URL_Dowload_File { get; set; }
    public required List<string> DefaultAdminExcludePermissions { get; set; }

    public VietNamAddressOption? VietNamAddressApi { get; set; }
    public GraphOption? GraphApi { get; set; }
}

public class VietNamAddressOption
{
    public string? BaseUrl { get; set; }
}

public class GraphOption
{
    public string? AvatarUrl { get; set; }
    public string? AvatarValueUrl { get; set; }
    public string? UserInfoUrl { get; set; }
}
