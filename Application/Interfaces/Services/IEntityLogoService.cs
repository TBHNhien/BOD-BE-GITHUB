using Application.Common.Models;
using Microsoft.AspNetCore.Http;

namespace Application.Interfaces.Services;

public record EntityLogoUploadResult(ulong LogoFileId);

public record EntityLogoStreamResult(Stream Stream, string FileName, string ContentType);

public interface IEntityLogoService
{
    Task<AppResponse<EntityLogoUploadResult>> UploadProjectLogoAsync(
        ulong projectId, IFormFile? file, CancellationToken cancellationToken = default);
    Task<AppResponse> DeleteProjectLogoAsync(
        ulong projectId, CancellationToken cancellationToken = default);
    Task<EntityLogoStreamResult?> GetProjectLogoStreamAsync(
        ulong projectId, CancellationToken cancellationToken = default);

    Task<AppResponse<EntityLogoUploadResult>> UploadCustomerLogoAsync(
        ulong partnerId, IFormFile? file, CancellationToken cancellationToken = default);
    Task<AppResponse> DeleteCustomerLogoAsync(
        ulong partnerId, CancellationToken cancellationToken = default);
    Task<EntityLogoStreamResult?> GetCustomerLogoStreamAsync(
        ulong partnerId, CancellationToken cancellationToken = default);

    Task<AppResponse<EntityLogoUploadResult>> UploadProductLogoAsync(
        ulong productId, IFormFile? file, CancellationToken cancellationToken = default);
    Task<AppResponse> DeleteProductLogoAsync(
        ulong productId, CancellationToken cancellationToken = default);
    Task<EntityLogoStreamResult?> GetProductLogoStreamAsync(
        ulong productId, CancellationToken cancellationToken = default);

    Task<AppResponse<EntityLogoUploadResult>> UploadUserAvatarAsync(
        ulong userId, IFormFile? file, CancellationToken cancellationToken = default);
    Task<AppResponse> DeleteUserAvatarAsync(
        ulong userId, CancellationToken cancellationToken = default);
    Task<EntityLogoStreamResult?> GetUserAvatarStreamAsync(
        ulong userId, CancellationToken cancellationToken = default);
}
