using Domain.Entities.Business;

namespace Application.Interfaces.Repositories.Business;

public interface IAiChatExchangeRepository : IBaseRepository<AiChatExchange>
{
    Task<List<AiChatExchange>> GetHistoryAsync(
        ulong userId, ulong? beforeId, int limit, CancellationToken cancellationToken);
}
