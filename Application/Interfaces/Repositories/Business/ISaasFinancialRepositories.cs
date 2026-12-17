using Domain.Entities.Business;

namespace Application.Interfaces.Repositories.Business;

public interface ISaasContractRepository : IBaseRepository<SaasContract>
{
    Task<SaasContract?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken);
    Task<SaasContract?> GetByOpportunityIdForUpdateAsync(ulong opportunityId, CancellationToken cancellationToken);
    Task<SaasContract?> GetDetailsAsync(ulong id, CancellationToken cancellationToken);
    Task<List<SaasContract>> GetListWithDetailsAsync(
        ulong? productId,
        ulong? partnerId,
        ulong? subscriptionId,
        Domain.Enums.SaasContractStatus? status,
        DateOnly? from,
        DateOnly? to,
        CancellationToken cancellationToken);
    Task<decimal> GetScheduledAmountAsync(ulong contractId, ulong? excludeScheduleId, CancellationToken cancellationToken);
    Task<decimal> GetCollectedAmountAsync(ulong contractId, CancellationToken cancellationToken);
}

public interface ISaasPaymentScheduleRepository : IBaseRepository<SaasPaymentSchedule>
{
    Task<SaasPaymentSchedule?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken);
    Task<List<SaasPaymentSchedule>> GetByContractIdWithReceiptsAsync(ulong contractId, CancellationToken cancellationToken);
    Task<SaasPaymentSchedule?> GetDetailsAsync(ulong id, CancellationToken cancellationToken);
    Task<decimal> GetCollectedAmountAsync(ulong scheduleId, ulong? excludeReceiptId, CancellationToken cancellationToken);
}

public interface ISaasReceiptRepository : IBaseRepository<SaasReceipt>
{
    Task<SaasReceipt?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken);
    Task<List<SaasReceipt>> GetByScheduleIdAsync(ulong scheduleId, bool includeVoided, CancellationToken cancellationToken);
}
