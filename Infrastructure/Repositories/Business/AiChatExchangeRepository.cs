using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class AiChatExchangeRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<AiChatExchange>(dbContextResolver), IAiChatExchangeRepository
{
    public Task<List<AiChatExchange>> GetHistoryAsync(
        ulong userId, ulong? beforeId, int limit, CancellationToken cancellationToken)
    {
        var query = GetDbContext().AiChatExchanges.AsNoTracking()
            .Include(exchange => exchange.Images.OrderBy(image => image.SortOrder))
            .Where(exchange => exchange.UserId == userId);

        if (beforeId is { } id)
            query = query.Where(exchange => exchange.Id < id);

        return query.OrderByDescending(exchange => exchange.Id).Take(limit).ToListAsync(cancellationToken);
    }

    public Task<AiChatExchangeImage?> GetImageForUserAsync(
        ulong userId, ulong exchangeId, ulong imageId, CancellationToken cancellationToken) =>
        GetDbContext().AiChatExchangeImages.AsNoTracking()
            .FirstOrDefaultAsync(
                image => image.Id == imageId
                    && image.ExchangeId == exchangeId
                    && image.Exchange.UserId == userId,
                cancellationToken);
}
