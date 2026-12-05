using Application.Interfaces.Services;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.FileAttachments.Queries.GetProxyFileUrl;

public class GetProxyFileUrlQueryHandler(
    IEnumerable<IStorageService> storageServices
) : IRequestHandler<GetProxyFileUrlQuery, string?>
{
    public Task<string?> Handle(GetProxyFileUrlQuery request, CancellationToken cancellationToken)
    {
        // Mặc định luôn sử dụng Azure Blob Storage theo thiết kế dự án
        if (request.FilePath.TrimStart('/').StartsWith("project-private/", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult<string?>(null);
        var storage = storageServices.FirstOrDefault(s => s.StorageType == StorageTypeEnum.Azure);
        if (storage == null) return Task.FromResult<string?>(null);

        var finalUrl = storage.GetFileUrl(request.FilePath);
        return Task.FromResult<string?>(finalUrl);
    }
}
