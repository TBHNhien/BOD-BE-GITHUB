using System.Net;
using Application.Common.Configs;
using Application.Common.Constants;
using Application.Common.Localization;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.System;
using Domain.Enums;
using Infrastructure.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services;

public class EntityLogoService(
    MebiCoreDbContext dbContext,
    IFileAttachmentRepository fileAttachmentRepository,
    IFileService fileService,
    IUnitOfWork unitOfWork,
    IOptions<AzureConfig> azureOptions) : IEntityLogoService
{
    private const long MaxLogoBytes = 5 * 1024 * 1024;

    private StorageTypeEnum PreferredStorageType =>
        !string.IsNullOrWhiteSpace(azureOptions.Value?.BlobStorage?.ConnectionString)
            ? StorageTypeEnum.Azure
            : StorageTypeEnum.Local;

    private static readonly Dictionary<string, string> AllowedImageContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".webp"] = "image/webp",
        [".gif"] = "image/gif"
    };

    public Task<AppResponse<EntityLogoUploadResult>> UploadProjectLogoAsync(
        ulong projectId, IFormFile? file, CancellationToken cancellationToken = default) =>
        UploadLogoCoreAsync(
            file,
            ct => dbContext.Projects.AsNoTracking().AnyAsync(p => p.Id == projectId, ct),
            async ct =>
            {
                var project = await dbContext.Projects
                    .Include(p => p.LogoFile)
                    .FirstOrDefaultAsync(p => p.Id == projectId, ct);
                return project == null
                    ? null
                    : (project.LogoFile, (Action<ulong>)(fileId => project.LogoFileId = fileId));
            },
            MessageConstants.Project.NotFound,
            cancellationToken);

    public Task<AppResponse> DeleteProjectLogoAsync(
        ulong projectId, CancellationToken cancellationToken = default) =>
        DeleteLogoCoreAsync(
            async ct =>
            {
                var project = await dbContext.Projects
                    .Include(p => p.LogoFile)
                    .FirstOrDefaultAsync(p => p.Id == projectId, ct);
                return project == null
                    ? null
                    : (project.LogoFile, (Action)(() => project.LogoFileId = null));
            },
            MessageConstants.Project.NotFound,
            cancellationToken);

    public async Task<EntityLogoStreamResult?> GetProjectLogoStreamAsync(
        ulong projectId, CancellationToken cancellationToken = default)
    {
        var logoFile = await dbContext.Projects
            .AsNoTracking()
            .Where(p => p.Id == projectId && p.LogoFileId != null)
            .Select(p => p.LogoFile)
            .FirstOrDefaultAsync(cancellationToken);

        return await OpenStreamAsync(logoFile, cancellationToken);
    }

    public Task<AppResponse<EntityLogoUploadResult>> UploadCustomerLogoAsync(
        ulong partnerId, IFormFile? file, CancellationToken cancellationToken = default) =>
        UploadLogoCoreAsync(
            file,
            ct => dbContext.Partners.AsNoTracking().AnyAsync(p => p.Id == partnerId, ct),
            async ct =>
            {
                var partner = await dbContext.Partners
                    .Include(p => p.LogoFile)
                    .FirstOrDefaultAsync(p => p.Id == partnerId, ct);
                return partner == null
                    ? null
                    : (partner.LogoFile, (Action<ulong>)(fileId => partner.LogoFileId = fileId));
            },
            MessageConstants.Http.NotFound,
            cancellationToken);

    public Task<AppResponse> DeleteCustomerLogoAsync(
        ulong partnerId, CancellationToken cancellationToken = default) =>
        DeleteLogoCoreAsync(
            async ct =>
            {
                var partner = await dbContext.Partners
                    .Include(p => p.LogoFile)
                    .FirstOrDefaultAsync(p => p.Id == partnerId, ct);
                return partner == null
                    ? null
                    : (partner.LogoFile, (Action)(() => partner.LogoFileId = null));
            },
            MessageConstants.Http.NotFound,
            cancellationToken);

    public async Task<EntityLogoStreamResult?> GetCustomerLogoStreamAsync(
        ulong partnerId, CancellationToken cancellationToken = default)
    {
        var logoFile = await dbContext.Partners
            .AsNoTracking()
            .Where(p => p.Id == partnerId && p.LogoFileId != null)
            .Select(p => p.LogoFile)
            .FirstOrDefaultAsync(cancellationToken);

        return await OpenStreamAsync(logoFile, cancellationToken);
    }

    public Task<AppResponse<EntityLogoUploadResult>> UploadProductLogoAsync(
        ulong productId, IFormFile? file, CancellationToken cancellationToken = default) =>
        UploadLogoCoreAsync(
            file,
            ct => dbContext.Products.AsNoTracking().AnyAsync(p => p.Id == productId, ct),
            async ct =>
            {
                var product = await dbContext.Products
                    .Include(p => p.LogoFile)
                    .FirstOrDefaultAsync(p => p.Id == productId, ct);
                return product == null
                    ? null
                    : (product.LogoFile, (Action<ulong>)(fileId => product.LogoFileId = fileId));
            },
            MessageConstants.Product.NotFound,
            cancellationToken);

    public Task<AppResponse> DeleteProductLogoAsync(
        ulong productId, CancellationToken cancellationToken = default) =>
        DeleteLogoCoreAsync(
            async ct =>
            {
                var product = await dbContext.Products
                    .Include(p => p.LogoFile)
                    .FirstOrDefaultAsync(p => p.Id == productId, ct);
                return product == null
                    ? null
                    : (product.LogoFile, (Action)(() => product.LogoFileId = null));
            },
            MessageConstants.Product.NotFound,
            cancellationToken);

    public async Task<EntityLogoStreamResult?> GetProductLogoStreamAsync(
        ulong productId, CancellationToken cancellationToken = default)
    {
        var logoFile = await dbContext.Products
            .AsNoTracking()
            .Where(p => p.Id == productId && p.LogoFileId != null)
            .Select(p => p.LogoFile)
            .FirstOrDefaultAsync(cancellationToken);

        return await OpenStreamAsync(logoFile, cancellationToken);
    }

    // AvatarId có thể do client tự gán (PATCH /users/me) nên trỏ tới file bất kỳ:
    // không xoá file cũ khi thay/xoá ảnh, và chỉ stream ảnh SHARED.
    // shortcut: ảnh cũ nằm lại trên storage, dọn khi có job quét file mồ côi.
    public Task<AppResponse<EntityLogoUploadResult>> UploadUserAvatarAsync(
        ulong userId, IFormFile? file, CancellationToken cancellationToken = default) =>
        UploadLogoCoreAsync(
            file,
            ct => dbContext.Users.AsNoTracking().AnyAsync(u => u.Id == userId, ct),
            async ct =>
            {
                var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
                return user == null
                    ? null
                    : (null, (Action<ulong>)(fileId => user.AvatarId = fileId));
            },
            MessageConstants.User.NotFound,
            cancellationToken);

    public Task<AppResponse> DeleteUserAvatarAsync(
        ulong userId, CancellationToken cancellationToken = default) =>
        DeleteLogoCoreAsync(
            async ct =>
            {
                var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
                return user == null
                    ? null
                    : (null, (Action)(() => user.AvatarId = null));
            },
            MessageConstants.User.NotFound,
            cancellationToken);

    public async Task<EntityLogoStreamResult?> GetUserAvatarStreamAsync(
        ulong userId, CancellationToken cancellationToken = default)
    {
        var avatar = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == userId && u.AvatarId != null)
            .Select(u => u.Avatar)
            .FirstOrDefaultAsync(cancellationToken);

        if (avatar?.ContentType == null
            || avatar.AccessScope != FileAccessScope.SHARED
            || !AllowedImageContentTypes.ContainsValue(avatar.ContentType))
            return null;

        return await OpenStreamAsync(avatar, cancellationToken);
    }

    private async Task<AppResponse<EntityLogoUploadResult>> UploadLogoCoreAsync(
        IFormFile? file,
        Func<CancellationToken, Task<bool>> targetExistsAsync,
        Func<CancellationToken, Task<(FileAttachment? OldLogo, Action<ulong> SetLogoId)?>> loadTargetAsync,
        string notFoundMessage,
        CancellationToken cancellationToken)
    {
        if (file == null || file.Length <= 0)
            return AppResponse<EntityLogoUploadResult>.Fail(
                L.Get("EntityLogo_FileRequired"), statusCode: HttpStatusCode.BadRequest);

        if (file.Length > MaxLogoBytes)
            return AppResponse<EntityLogoUploadResult>.Fail(
                L.Get("EntityLogo_MaxSize5Mb"), statusCode: HttpStatusCode.BadRequest);

        var fileName = Path.GetFileName(file.FileName);
        var ext = Path.GetExtension(fileName);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedImageContentTypes.TryGetValue(ext, out var contentType))
            return AppResponse<EntityLogoUploadResult>.Fail(
                L.Get("EntityLogo_SupportedFormats"), statusCode: HttpStatusCode.BadRequest);

        if (!await targetExistsAsync(cancellationToken))
            return AppResponse<EntityLogoUploadResult>.Fail(
                notFoundMessage, statusCode: HttpStatusCode.NotFound);

        FileAttachment? uploadedFile = null;
        FileAttachment? oldLogo = null;
        try
        {
            // Upload file outside the DB transaction to avoid holding locks/connections during I/O.
            await using (var stream = file.OpenReadStream())
            {
                uploadedFile = await fileService.UploadFileAsync(
                    stream,
                    fileName,
                    contentType,
                    PreferredStorageType,
                    thumbnailWidth: 256,
                    thumbnailQuality: 85,
                    cancellationToken: cancellationToken);
            }
            uploadedFile.AccessScope = FileAccessScope.SHARED;
            uploadedFile.OwnerProjectId = null;

            var response = await unitOfWork.ExecuteInTransactionAsync<AppResponse<EntityLogoUploadResult>>(async ct =>
            {
                var target = await loadTargetAsync(ct);
                if (target == null)
                    return AppResponse<EntityLogoUploadResult>.Fail(
                        notFoundMessage, statusCode: HttpStatusCode.NotFound);

                oldLogo = target.Value.OldLogo;

                fileAttachmentRepository.Add(uploadedFile);
                await fileAttachmentRepository.SaveChangesAsync(ct);

                target.Value.SetLogoId(uploadedFile.Id);
                await dbContext.SaveChangesAsync(ct);

                return AppResponse<EntityLogoUploadResult>.Success(new EntityLogoUploadResult(uploadedFile.Id));
            }, cancellationToken: cancellationToken);

            if (response.Result && oldLogo != null)
                await TryDeletePhysicalAsync(oldLogo);
            else if (!response.Result && uploadedFile != null)
                await TryDeletePhysicalAsync(uploadedFile);

            return response;
        }
        catch
        {
            if (uploadedFile != null)
                await TryDeletePhysicalAsync(uploadedFile);
            throw;
        }
    }

    private async Task<AppResponse> DeleteLogoCoreAsync(
        Func<CancellationToken, Task<(FileAttachment? OldLogo, Action ClearLogoId)?>> loadTargetAsync,
        string notFoundMessage,
        CancellationToken cancellationToken)
    {
        FileAttachment? oldLogo = null;
        var response = await unitOfWork.ExecuteInTransactionAsync<AppResponse>(async ct =>
        {
            var target = await loadTargetAsync(ct);
            if (target == null)
                return AppResponse.Fail(notFoundMessage, statusCode: HttpStatusCode.NotFound);

            oldLogo = target.Value.OldLogo;
            target.Value.ClearLogoId();
            await dbContext.SaveChangesAsync(ct);

            return AppResponse.Success();
        }, cancellationToken: cancellationToken);

        if (response.Result && oldLogo != null)
            await TryDeletePhysicalAsync(oldLogo);

        return response;
    }

    private async Task<EntityLogoStreamResult?> OpenStreamAsync(
        FileAttachment? file, CancellationToken cancellationToken)
    {
        if (file == null)
            return null;

        var stream = await fileService.GetFileStreamAsync(file, cancellationToken);
        if (ReferenceEquals(stream, Stream.Null))
            return null;

        var contentType = string.IsNullOrWhiteSpace(file.ContentType) ? "image/png" : file.ContentType;
        return new EntityLogoStreamResult(stream, file.FileName, contentType);
    }

    private async Task TryDeletePhysicalAsync(FileAttachment? file)
    {
        if (file == null) return;
        try
        {
            await fileService.DeleteFileAsync(file, CancellationToken.None);
        }
        catch
        {
            // Ignore cleanup errors for old files on disk.
        }
    }
}
