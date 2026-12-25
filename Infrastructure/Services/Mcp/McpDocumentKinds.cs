using System.Text;
using Application.Interfaces.Services.Mcp;

namespace Infrastructure.Services.Mcp;

/// <summary>What makes a library document a template or an image, for the lists and the single files alike.</summary>
internal static class McpDocumentKinds
{
    public static readonly string[] TemplateExtensions = [".docx", ".pptx", ".xlsx", ".pdf"];
    public static readonly string[] ImageExtensions = [".png", ".jpg", ".jpeg", ".webp"];

    // "Mẫu" also covers "Biểu mẫu".
    private static readonly string[] TemplateFolderWords = ["template", "mẫu"];

    public static string[] ExtensionsOf(McpDocumentKind kind) =>
        kind == McpDocumentKind.Template ? TemplateExtensions : ImageExtensions;

    /// <summary>Whether a folder of the path is a template folder, so its subfolders count too.</summary>
    /// <remarks>SharePoint may store "ẫ" as one character or as a letter with separate marks.</remarks>
    public static bool IsTemplateFolder(string? folderPath)
    {
        var path = (folderPath ?? string.Empty).Normalize(NormalizationForm.FormC);
        return TemplateFolderWords.Any(word => path.Contains(word, StringComparison.OrdinalIgnoreCase));
    }

    public static McpDocumentKind? Of(string fileName, string? folderPath)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (ImageExtensions.Contains(extension))
            return McpDocumentKind.Image;

        return TemplateExtensions.Contains(extension) && IsTemplateFolder(folderPath) ? McpDocumentKind.Template : null;
    }
}
