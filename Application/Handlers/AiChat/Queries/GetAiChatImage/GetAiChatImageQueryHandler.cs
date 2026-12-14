using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.AiChat.Queries.GetAiChatImage;

public class GetAiChatImageQueryHandler(
    ICurrentUserService currentUser,
    IAiChatExchangeRepository repository,
    IEnumerable<IStorageService> storageServices)
    : IRequestHandler<GetAiChatImageQuery, AiChatImageStreamResult?>
{
    private readonly IStorageService _storage = storageServices.Single(s => s.StorageType == StorageTypeEnum.AiChatPrivate);

    public async Task<AiChatImageStreamResult?> Handle(
        GetAiChatImageQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId || userId == 0)
            return null;

        var image = await repository.GetImageForUserAsync(userId, request.ExchangeId, request.ImageId, cancellationToken);
        if (image is null)
            return null;

        var stream = await _storage.GetFileStreamAsync(image.FilePath, cancellationToken);
        if (ReferenceEquals(stream, Stream.Null))
            return null;

        return new AiChatImageStreamResult(stream, image.FileName, image.ContentType);
    }
}
