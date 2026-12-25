using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Domain.Enums;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class SaasContractRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<SaasContract>(dbContextResolver), ISaasContractRepository
{
    public Task<SaasContract?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken) =>
        GetDbContext().SaasContracts
            .FromSql($"SELECT * FROM saas_contracts WHERE id = {checked((long)id)} AND deleted_at IS NULL FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);

    public Task<SaasContract?> GetByOpportunityIdForUpdateAsync(ulong opportunityId, CancellationToken cancellationToken) =>
        GetDbContext().SaasContracts
            .FromSql($"SELECT * FROM saas_contracts WHERE opportunity_id = {checked((long)opportunityId)} AND deleted_at IS NULL FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<SaasContract?> GetDetailsAsync(ulong id, CancellationToken cancellationToken)
    {
        using var scope = GetDbContext().DisableSoftDelete();
        return await GetDbContext().SaasContracts
            .AsNoTracking()
            .AsSplitQuery()
            .Include(c => c.Opportunity)
            .Include(c => c.Subscription)
            .Include(c => c.Product)
            .Include(c => c.Partner)
                .ThenInclude(p => p.Contacts.Where(pc => pc.DeletedAt == null).OrderBy(pc => pc.Name).ThenBy(pc => pc.Id))
            .Include(c => c.PaymentSchedules.Where(s => s.DeletedAt == null).OrderBy(s => s.DueDate).ThenBy(s => s.Id))
                .ThenInclude(s => s.Receipts.Where(r => r.DeletedAt == null).OrderBy(r => r.ReceivedDate).ThenBy(r => r.Id))
            .FirstOrDefaultAsync(c => c.Id == id && c.DeletedAt == null, cancellationToken);
    }

    public async Task<List<SaasContract>> GetListWithDetailsAsync(
        ulong? productId,
        ulong? partnerId,
        ulong? subscriptionId,
        SaasContractStatus? status,
        DateOnly? from,
        DateOnly? to,
        CancellationToken cancellationToken)
    {
        using var scope = GetDbContext().DisableSoftDelete();
        var query = GetDbContext().SaasContracts
            .AsNoTracking()
            .AsSplitQuery()
            .Include(c => c.Opportunity)
            .Include(c => c.Subscription)
            .Include(c => c.Product)
            .Include(c => c.Partner)
                .ThenInclude(p => p.Contacts.Where(pc => pc.DeletedAt == null).OrderBy(pc => pc.Name).ThenBy(pc => pc.Id))
            .Include(c => c.PaymentSchedules.Where(s => s.DeletedAt == null))
                .ThenInclude(s => s.Receipts.Where(r => r.DeletedAt == null && !r.IsVoided))
            .Where(c => c.DeletedAt == null);

        if (productId.HasValue) query = query.Where(c => c.ProductId == productId.Value);
        if (partnerId.HasValue) query = query.Where(c => c.PartnerId == partnerId.Value);
        if (subscriptionId.HasValue) query = query.Where(c => c.SubscriptionId == subscriptionId.Value);
        if (status.HasValue) query = query.Where(c => c.Status == status.Value);
        if (from.HasValue) query = query.Where(c => c.SignedAt >= from.Value);
        if (to.HasValue) query = query.Where(c => c.SignedAt <= to.Value);

        return await query
            .OrderByDescending(c => c.SignedAt)
            .ThenByDescending(c => c.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<decimal> GetScheduledAmountAsync(
        ulong contractId, ulong? excludeScheduleId, CancellationToken cancellationToken)
    {
        var query = GetDbContext().SaasPaymentSchedules
            .AsNoTracking()
            .Where(s => s.ContractId == contractId);

        if (excludeScheduleId.HasValue)
            query = query.Where(s => s.Id != excludeScheduleId.Value);

        return await query.SumAsync(s => (decimal?)s.Amount, cancellationToken) ?? 0m;
    }

    public async Task<decimal> GetCollectedAmountAsync(ulong contractId, CancellationToken cancellationToken) =>
        await GetDbContext().SaasReceipts
            .AsNoTracking()
            .Where(r => !r.IsVoided && r.PaymentSchedule.ContractId == contractId && r.PaymentSchedule.DeletedAt == null)
            .SumAsync(r => (decimal?)r.Amount, cancellationToken) ?? 0m;
}

public class SaasPaymentScheduleRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<SaasPaymentSchedule>(dbContextResolver), ISaasPaymentScheduleRepository
{
    public Task<SaasPaymentSchedule?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken) =>
        GetDbContext().SaasPaymentSchedules
            .FromSql($"SELECT * FROM saas_payment_schedules WHERE id = {checked((long)id)} AND deleted_at IS NULL FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);

    public Task<List<SaasPaymentSchedule>> GetByContractIdWithReceiptsAsync(ulong contractId, CancellationToken cancellationToken) =>
        GetDbContext().SaasPaymentSchedules
            .AsNoTracking()
            .AsSplitQuery()
            .Include(s => s.Receipts.OrderBy(r => r.ReceivedDate).ThenBy(r => r.Id))
            .Where(s => s.ContractId == contractId)
            .OrderBy(s => s.DueDate)
            .ThenBy(s => s.Id)
            .ToListAsync(cancellationToken);

    public Task<SaasPaymentSchedule?> GetDetailsAsync(ulong id, CancellationToken cancellationToken) =>
        GetDbContext().SaasPaymentSchedules
            .AsNoTracking()
            .AsSplitQuery()
            .Include(s => s.Receipts.OrderBy(r => r.ReceivedDate).ThenBy(r => r.Id))
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public async Task<decimal> GetCollectedAmountAsync(
        ulong scheduleId, ulong? excludeReceiptId, CancellationToken cancellationToken)
    {
        var query = GetDbContext().SaasReceipts
            .AsNoTracking()
            .Where(r => r.PaymentScheduleId == scheduleId && !r.IsVoided);

        if (excludeReceiptId.HasValue)
            query = query.Where(r => r.Id != excludeReceiptId.Value);

        return await query.SumAsync(r => (decimal?)r.Amount, cancellationToken) ?? 0m;
    }
}

public class SaasReceiptRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<SaasReceipt>(dbContextResolver), ISaasReceiptRepository
{
    public Task<SaasReceipt?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken) =>
        GetDbContext().SaasReceipts
            .FromSql($"SELECT * FROM saas_receipts WHERE id = {checked((long)id)} AND deleted_at IS NULL FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);

    public Task<List<SaasReceipt>> GetByScheduleIdAsync(
        ulong scheduleId, bool includeVoided, CancellationToken cancellationToken)
    {
        var query = GetDbContext().SaasReceipts
            .AsNoTracking()
            .Where(r => r.PaymentScheduleId == scheduleId);

        if (!includeVoided)
            query = query.Where(r => !r.IsVoided);

        return query
            .OrderBy(r => r.ReceivedDate)
            .ThenBy(r => r.Id)
            .ToListAsync(cancellationToken);
    }
}
