using Microsoft.AspNetCore.WebUtilities;

namespace Application.Handlers.Documents.Helpers;

public sealed record ParsedSharePointTarget(
    string SharePointUrl,
    string SiteHostname,
    string SitePath,
    string DriveName,
    string? RootFolderPath);

public static class SharePointUrlParser
{
    private static readonly string[] SharingShortcutSegments = [":f:", ":w:", ":x:", ":p:", ":b:", ":u:", ":i:", ":v:", ":o:"];

    public static bool TryParse(
        string? rawUrl,
        string? allowedHostname,
        out ParsedSharePointTarget? target,
        out string? errorMessage)
    {
        target = null;
        errorMessage = null;

        if (string.IsNullOrWhiteSpace(rawUrl))
        {
            errorMessage = "Vui lòng nhập đường dẫn SharePoint.";
            return false;
        }

        var trimmedUrl = rawUrl.Trim();
        if (trimmedUrl.Length > 2000)
        {
            errorMessage = "Đường dẫn SharePoint không được vượt quá 2000 ký tự.";
            return false;
        }

        if (!Uri.TryCreate(trimmedUrl, UriKind.Absolute, out var uri)
            || !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            errorMessage = "Đường dẫn SharePoint phải là URL HTTPS hợp lệ.";
            return false;
        }

        if (!uri.Host.EndsWith(".sharepoint.com", StringComparison.OrdinalIgnoreCase))
        {
            errorMessage = "Đường dẫn phải thuộc tên miền *.sharepoint.com.";
            return false;
        }

        if (!string.IsNullOrWhiteSpace(allowedHostname)
            && !string.Equals(uri.Host, allowedHostname.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            errorMessage = $"Đường dẫn SharePoint phải thuộc tenant '{allowedHostname.Trim()}'.";
            return false;
        }

        var rawPathSegments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (rawPathSegments.Any(s => SharingShortcutSegments.Contains(s, StringComparer.OrdinalIgnoreCase)))
        {
            errorMessage = "Không hỗ trợ link chia sẻ rút gọn (:f:/s/...). Vui lòng mở thư mục trên SharePoint và copy link trực tiếp trên thanh địa chỉ trình duyệt.";
            return false;
        }

        var query = QueryHelpers.ParseQuery(uri.Query);
        string resolvedPath;
        if (query.TryGetValue("id", out var idValues) && !string.IsNullOrWhiteSpace(idValues.FirstOrDefault()))
        {
            resolvedPath = idValues.First()!.Trim();
        }
        else
        {
            resolvedPath = Uri.UnescapeDataString(uri.AbsolutePath);
            resolvedPath = StripSharePointFormsSuffix(resolvedPath);
        }

        var segments = resolvedPath
            .Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim())
            .Where(s => !string.IsNullOrEmpty(s))
            .ToArray();

        if (segments.Any(s => s is "." or ".."))
        {
            errorMessage = "Đường dẫn SharePoint chứa ký tự không hợp lệ.";
            return false;
        }

        string sitePath;
        string[] afterSiteSegments;

        if (segments.Length >= 2 && (segments[0].Equals("sites", StringComparison.OrdinalIgnoreCase)
            || segments[0].Equals("teams", StringComparison.OrdinalIgnoreCase)))
        {
            sitePath = $"/{segments[0].ToLowerInvariant()}/{segments[1]}";
            afterSiteSegments = segments[2..];
        }
        else if (segments.Length == 1 && (segments[0].Equals("sites", StringComparison.OrdinalIgnoreCase)
            || segments[0].Equals("teams", StringComparison.OrdinalIgnoreCase)))
        {
            errorMessage = "Đường dẫn SharePoint thiếu tên site sau '/sites/'.";
            return false;
        }
        else
        {
            sitePath = "/";
            afterSiteSegments = segments;
        }

        var driveName = "Documents";
        string? rootFolderPath = null;

        if (afterSiteSegments.Length >= 1)
        {
            var librarySegment = afterSiteSegments[0];
            driveName = string.Equals(librarySegment, "Shared Documents", StringComparison.OrdinalIgnoreCase)
                ? "Documents"
                : librarySegment;

            if (afterSiteSegments.Length > 1)
            {
                rootFolderPath = string.Join('/', afterSiteSegments[1..]);
            }
        }

        target = new ParsedSharePointTarget(
            SharePointUrl: trimmedUrl,
            SiteHostname: uri.Host.Trim(),
            SitePath: sitePath,
            DriveName: driveName,
            RootFolderPath: string.IsNullOrWhiteSpace(rootFolderPath) ? null : rootFolderPath);

        return true;
    }

    public static string BuildDisplayUrl(string? siteHostname, string? sitePath, string? driveName, string? rootFolderPath)
    {
        if (string.IsNullOrWhiteSpace(siteHostname) || string.IsNullOrWhiteSpace(sitePath))
            return string.Empty;

        var host = siteHostname.Trim().TrimEnd('/');
        var normalizedSite = sitePath.Trim();
        if (!normalizedSite.StartsWith('/'))
            normalizedSite = "/" + normalizedSite;
        normalizedSite = normalizedSite.TrimEnd('/');

        var librarySegment = string.IsNullOrWhiteSpace(driveName)
            || string.Equals(driveName.Trim(), "Documents", StringComparison.OrdinalIgnoreCase)
            ? "Shared Documents"
            : driveName.Trim();

        var folder = rootFolderPath?.Trim().Trim('/');
        var fullServerPath = string.IsNullOrWhiteSpace(folder)
            ? $"{normalizedSite}/{librarySegment}"
            : $"{normalizedSite}/{librarySegment}/{folder}";

        return $"https://{host}{string.Join('/', fullServerPath.Split('/').Select(Uri.EscapeDataString))}";
    }

    private static string StripSharePointFormsSuffix(string path)
    {
        var formsIndex = path.IndexOf("/Forms/", StringComparison.OrdinalIgnoreCase);
        if (formsIndex >= 0)
            return path[..formsIndex];

        return path;
    }
}
