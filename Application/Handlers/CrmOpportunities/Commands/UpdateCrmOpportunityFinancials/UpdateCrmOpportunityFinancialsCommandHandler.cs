using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.CrmOpportunities.DTOs;
using Application.Handlers.CrmOpportunities.Queries.GetCrmOpportunityDetails;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmOpportunities.Commands.UpdateCrmOpportunityFinancials;

public class UpdateCrmOpportunityFinancialsCommandHandler(
    ICrmOpportunityRepository opportunityRepository,
    ISaasContractRepository saasContractRepository,
    IMediator mediator,
    IUnitOfWork unitOfWork
) : IRequestHandler<UpdateCrmOpportunityFinancialsCommand, AppResponse<CrmOpportunityDetailResponse>>
{
    public async Task<AppResponse<CrmOpportunityDetailResponse>> Handle(
        UpdateCrmOpportunityFinancialsCommand request,
        CancellationToken cancellationToken)
    {
        var updateResult = await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var opportunity = await opportunityRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == request.Id,
                cancellationToken: ct);

            if (opportunity == null)
                return AppResponse.Fail(MessageConstants.Crm.OpportunityNotFound, statusCode: HttpStatusCode.NotFound);

            if (opportunity.Stage != CrmPipelineStage.CLOSED_WON)
                return AppResponse.Fail("Chỉ được chỉnh sửa tài chính trên Opportunity đã chốt thắng (CLOSED_WON).", statusCode: HttpStatusCode.Conflict);

            var isSaas = opportunity.SaasSubscriptionId.HasValue
                || string.Equals(CrmLeadNeedTypeExtensions.Normalize(opportunity.NeedDescription), nameof(CrmLeadNeedType.SAAS), StringComparison.OrdinalIgnoreCase);
            if (!isSaas)
                return AppResponse.Fail("Endpoint này chỉ áp dụng cho Opportunity nhánh MebiOS/SaaS.", statusCode: HttpStatusCode.BadRequest);

            var contract = await saasContractRepository.GetByOpportunityIdForUpdateAsync(opportunity.Id, ct);

            if (request.FinalValueSpecified && request.FinalValue.HasValue && contract != null && request.FinalValue.Value != contract.ContractValue)
            {
                var scheduled = await saasContractRepository.GetScheduledAmountAsync(contract.Id, null, ct);
                if (request.FinalValue.Value < scheduled)
                {
                    return AppResponse.Fail(
                        $"Giá trị hợp đồng ({request.FinalValue.Value:N0}) không được nhỏ hơn tổng lịch thu đã lập ({scheduled:N0}).",
                        statusCode: HttpStatusCode.Conflict);
                }

                var collected = await saasContractRepository.GetCollectedAmountAsync(contract.Id, ct);
                if (request.FinalValue.Value < collected)
                {
                    return AppResponse.Fail(
                        $"Giá trị hợp đồng ({request.FinalValue.Value:N0}) không được nhỏ hơn tổng tiền đã thu ({collected:N0}).",
                        statusCode: HttpStatusCode.Conflict);
                }
            }

            if (request.FinalValueSpecified && request.FinalValue.HasValue)
                opportunity.ExpectedValue = request.FinalValue.Value;
            if (request.CostSpecified)
                opportunity.Cost = request.Cost;
            if (request.CostNoteSpecified)
                opportunity.CostNote = request.CostNote;
            if (request.ClosedAtSpecified && request.ClosedAt.HasValue)
                opportunity.ClosedAt = request.ClosedAt.Value;

            opportunityRepository.Update(opportunity);

            if (contract != null)
            {
                if (request.FinalValueSpecified && request.FinalValue.HasValue)
                    contract.ContractValue = request.FinalValue.Value;
                if (request.ClosedAtSpecified && request.ClosedAt.HasValue)
                    contract.SignedAt = request.ClosedAt.Value;
                saasContractRepository.Update(contract);
            }

            await opportunityRepository.SaveChangesAsync(ct);
            return AppResponse.Success(MessageConstants.MessageResponse.Success);
        }, cancellationToken: cancellationToken);

        if (!updateResult.Result)
        {
            return AppResponse<CrmOpportunityDetailResponse>.Fail(
                updateResult.Message,
                statusCode: (HttpStatusCode)updateResult.StatusCode);
        }

        return await mediator.Send(new GetCrmOpportunityDetailsQuery { Id = request.Id }, cancellationToken);
    }
}
