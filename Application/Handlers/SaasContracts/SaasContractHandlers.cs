using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.SaasContracts.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.SaasContracts;

public class GetSaasContractsQueryHandler(
    ISaasContractRepository contractRepository,
    IDateTimeService dateTimeService)
    : IRequestHandler<GetSaasContractsQuery, AppResponse<List<SaasContractResponse>>>
{
    public async Task<AppResponse<List<SaasContractResponse>>> Handle(
        GetSaasContractsQuery request, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(dateTimeService.SeaNow);
        var contracts = await contractRepository.GetListWithDetailsAsync(
            request.ProductId,
            request.PartnerId,
            request.SubscriptionId,
            request.Status,
            request.From,
            request.To,
            cancellationToken);

        return AppResponse<List<SaasContractResponse>>.Success(
            contracts.Select(c => SaasContractResponse.FromEntity(c, today, includeSchedules: false)).ToList());
    }
}

public class GetSaasContractDetailsQueryHandler(
    ISaasContractRepository contractRepository,
    IDateTimeService dateTimeService)
    : IRequestHandler<GetSaasContractDetailsQuery, AppResponse<SaasContractResponse>>
{
    public async Task<AppResponse<SaasContractResponse>> Handle(
        GetSaasContractDetailsQuery request, CancellationToken cancellationToken)
    {
        var contract = await contractRepository.GetDetailsAsync(request.Id, cancellationToken);
        if (contract == null)
            return AppResponse<SaasContractResponse>.Fail("Không tìm thấy hợp đồng SaaS.", statusCode: HttpStatusCode.NotFound);

        var today = DateOnly.FromDateTime(dateTimeService.SeaNow);
        return AppResponse<SaasContractResponse>.Success(
            SaasContractResponse.FromEntity(contract, today, includeSchedules: true));
    }
}

public class CreateSaasContractCommandHandler(
    ISaasContractRepository contractRepository,
    ISaasSubscriptionRepository subscriptionRepository,
    IProductRepository productRepository,
    IPartnerRepository partnerRepository,
    IDateTimeService dateTimeService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateSaasContractCommand, AppResponse<SaasContractResponse>>
{
    public async Task<AppResponse<SaasContractResponse>> Handle(
        CreateSaasContractCommand request, CancellationToken cancellationToken)
    {
        ulong? createdId = null;

        var result = await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var subscription = await subscriptionRepository.GetForUpdateAsync(request.SubscriptionId, ct);
            if (subscription == null)
                return AppResponse.Fail(MessageConstants.Crm.SaasSubscriptionNotFound, statusCode: HttpStatusCode.NotFound);

            var productId = request.ProductId ?? subscription.ProductId;
            if (!productId.HasValue)
                return AppResponse.Fail(MessageConstants.Product.NotFound, statusCode: HttpStatusCode.BadRequest);
            if (subscription.ProductId.HasValue && productId.Value != subscription.ProductId.Value)
                return AppResponse.Fail("Sản phẩm của hợp đồng không khớp với sản phẩm của thuê bao.", statusCode: HttpStatusCode.BadRequest);
            if (!await productRepository.AnyAsync(p => p.Id == productId.Value, ct))
                return AppResponse.Fail(MessageConstants.Product.NotFound, statusCode: HttpStatusCode.BadRequest);

            var partnerId = request.PartnerId ?? subscription.PartnerId;
            if (!partnerId.HasValue)
                return AppResponse.Fail(MessageConstants.Project.CustomerInvalid, statusCode: HttpStatusCode.BadRequest);
            if (subscription.PartnerId.HasValue && partnerId.Value != subscription.PartnerId.Value)
                return AppResponse.Fail("Khách hàng của hợp đồng không khớp với khách hàng của thuê bao.", statusCode: HttpStatusCode.BadRequest);
            if (!await partnerRepository.AnyAsync(p => p.Id == partnerId.Value, ct))
                return AppResponse.Fail(MessageConstants.Project.CustomerInvalid, statusCode: HttpStatusCode.BadRequest);

            var contract = new SaasContract
            {
                SubscriptionId = subscription.Id,
                ProductId = productId.Value,
                PartnerId = partnerId.Value,
                ContractValue = request.ContractValue,
                SignedAt = request.SignedAt,
                StartDate = request.StartDate,
                EndDate = request.EndDate,
                BillingCycle = request.BillingCycle,
                Currency = request.Currency,
                Status = SaasContractStatus.CONFIRMED,
                Notes = request.Notes
            };

            contractRepository.Add(contract);
            await contractRepository.SaveChangesAsync(ct);
            createdId = contract.Id;
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);

        if (!result.Result || !createdId.HasValue)
            return AppResponse<SaasContractResponse>.Fail(result.Message, statusCode: (HttpStatusCode)result.StatusCode);

        var created = await contractRepository.GetDetailsAsync(createdId.Value, cancellationToken);
        var today = DateOnly.FromDateTime(dateTimeService.SeaNow);
        return AppResponse<SaasContractResponse>.Success(
            SaasContractResponse.FromEntity(created!, today, includeSchedules: true),
            statusCode: HttpStatusCode.Created);
    }
}

public class UpdateSaasContractCommandHandler(
    ISaasContractRepository contractRepository,
    ICrmOpportunityRepository opportunityRepository,
    IDateTimeService dateTimeService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateSaasContractCommand, AppResponse<SaasContractResponse>>
{
    public async Task<AppResponse<SaasContractResponse>> Handle(
        UpdateSaasContractCommand request, CancellationToken cancellationToken)
    {
        var result = await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var contract = await contractRepository.GetForUpdateAsync(request.Id, ct);
            if (contract == null)
                return AppResponse.Fail("Không tìm thấy hợp đồng SaaS.", statusCode: HttpStatusCode.NotFound);

            if (contract.Status == SaasContractStatus.CANCELED)
                return AppResponse.Fail("Không thể chỉnh sửa hợp đồng đã hủy.", statusCode: HttpStatusCode.Conflict);

            var scheduled = await contractRepository.GetScheduledAmountAsync(contract.Id, null, ct);
            if (request.ContractValue < scheduled)
            {
                return AppResponse.Fail(
                    $"Giá trị hợp đồng ({request.ContractValue:N0}) không được nhỏ hơn tổng lịch thu đã lập ({scheduled:N0}).",
                    statusCode: HttpStatusCode.Conflict);
            }

            var collected = await contractRepository.GetCollectedAmountAsync(contract.Id, ct);
            if (request.ContractValue < collected)
            {
                return AppResponse.Fail(
                    $"Giá trị hợp đồng ({request.ContractValue:N0}) không được nhỏ hơn tổng tiền đã thu ({collected:N0}).",
                    statusCode: HttpStatusCode.Conflict);
            }

            contract.ContractValue = request.ContractValue;
            contract.SignedAt = request.SignedAt;
            contract.StartDate = request.StartDate;
            contract.EndDate = request.EndDate;
            contract.BillingCycle = request.BillingCycle;
            contract.Notes = request.Notes;
            contractRepository.Update(contract);

            // Keep linked opportunity finalValue/closedAt synchronized as one source of truth (§5.2)
            if (contract.OpportunityId.HasValue)
            {
                var opportunity = await opportunityRepository.FirstOrDefaultAsync(
                    predicate: o => o.Id == contract.OpportunityId.Value,
                    cancellationToken: ct);
                if (opportunity != null)
                {
                    opportunity.ExpectedValue = request.ContractValue;
                    opportunity.ClosedAt = request.SignedAt;
                    opportunityRepository.Update(opportunity);
                }
            }

            await contractRepository.SaveChangesAsync(ct);
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);

        if (!result.Result)
            return AppResponse<SaasContractResponse>.Fail(result.Message, statusCode: (HttpStatusCode)result.StatusCode);

        var updated = await contractRepository.GetDetailsAsync(request.Id, cancellationToken);
        var today = DateOnly.FromDateTime(dateTimeService.SeaNow);
        return AppResponse<SaasContractResponse>.Success(
            SaasContractResponse.FromEntity(updated!, today, includeSchedules: true));
    }
}

public class CancelSaasContractCommandHandler(
    ISaasContractRepository contractRepository,
    IDateTimeService dateTimeService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CancelSaasContractCommand, AppResponse<SaasContractResponse>>
{
    public async Task<AppResponse<SaasContractResponse>> Handle(
        CancelSaasContractCommand request, CancellationToken cancellationToken)
    {
        var result = await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var contract = await contractRepository.GetForUpdateAsync(request.Id, ct);
            if (contract == null)
                return AppResponse.Fail("Không tìm thấy hợp đồng SaaS.", statusCode: HttpStatusCode.NotFound);

            if (contract.Status == SaasContractStatus.CANCELED)
                return AppResponse.Success();

            var collected = await contractRepository.GetCollectedAmountAsync(contract.Id, ct);
            if (collected > 0m)
            {
                return AppResponse.Fail(
                    "Không thể hủy hợp đồng đã có giao dịch thực thu hợp lệ. Vui lòng void các giao dịch thu trước.",
                    statusCode: HttpStatusCode.Conflict);
            }

            contract.Status = SaasContractStatus.CANCELED;
            contractRepository.Update(contract);
            await contractRepository.SaveChangesAsync(ct);
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);

        if (!result.Result)
            return AppResponse<SaasContractResponse>.Fail(result.Message, statusCode: (HttpStatusCode)result.StatusCode);

        var updated = await contractRepository.GetDetailsAsync(request.Id, cancellationToken);
        var today = DateOnly.FromDateTime(dateTimeService.SeaNow);
        return AppResponse<SaasContractResponse>.Success(
            SaasContractResponse.FromEntity(updated!, today, includeSchedules: true));
    }
}
