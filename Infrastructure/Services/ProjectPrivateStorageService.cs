using Application.Common.Configs;
using Application.Interfaces.Services;
using Domain.Enums;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services;

// Private documents never enter the public web root or the public Azure container.
public sealed class ProjectPrivateStorageService(IOptions<AppConfig> options) : IStorageService
{
    public StorageTypeEnum StorageType => StorageTypeEnum.ProjectPrivate;
    private string Root => Path.GetFullPath(options.Value.ProjectDocumentsPath ?? Path.Combine(AppContext.BaseDirectory, "project-documents"));
    public string GetFileUrl(string filePath) => throw new InvalidOperationException("Private project documents have no public storage URL.");
    private string Resolve(string key)
    {
        if (!key.StartsWith("project-private/", StringComparison.Ordinal) || !Guid.TryParseExact(key[16..], "N", out _))
            throw new InvalidOperationException("Invalid private document key.");
        return Path.Combine(Root, key[16..]);
    }
    public async Task<string> UploadFileAsync(Stream stream, string fileName, string contentType, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(Root);
        var key = "project-private/" + Guid.NewGuid().ToString("N");
        try
        {
            await using var target = new FileStream(Resolve(key), FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true);
            if (stream.CanSeek) stream.Position = 0;
            await stream.CopyToAsync(target, cancellationToken);
        }
        catch
        {
            File.Delete(Resolve(key));
            throw;
        }
        return key;
    }
    public Task<Stream> GetFileStreamAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var path = Resolve(filePath);
        return Task.FromResult<Stream>(File.Exists(path) ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true) : Stream.Null);
    }
    public async Task<string> GetFileBase64Async(string filePath, CancellationToken cancellationToken = default)
    {
        await using var stream = await GetFileStreamAsync(filePath, cancellationToken);
        using var buffer = new MemoryStream(); await stream.CopyToAsync(buffer, cancellationToken);
        return Convert.ToBase64String(buffer.ToArray());
    }
    public Task DeleteFileAsync(string filePath, CancellationToken cancellationToken = default)
    { File.Delete(Resolve(filePath)); return Task.CompletedTask; }
}
