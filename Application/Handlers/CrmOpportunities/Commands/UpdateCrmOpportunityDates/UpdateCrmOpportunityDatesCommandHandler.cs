using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.CrmOpportunities.DTOs;
using Application.Handlers.CrmOpportunities.Queries.GetCrmOpportunityDetails;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmOpportunities.Commands.UpdateCrmOpportunityDates;

public class UpdateCrmOpportunityDatesCommandHandler(
    ICrmOpportunityRepository opportunityRepository,
    ICrmOpportunityStageHistoryRepository stageHistoryRepository,
    ICrmLeadRepository leadRepository,
    ISaasContractRepository saasContractRepository,
    IMediator mediator,
    IUnitOfWork unitOfWork
) : IRequestHandler<UpdateCrmOpportunityDatesCommand, AppResponse<CrmOpportunityDetailResponse>>
{
    public async Task<AppResponse<CrmOpportunityDetailResponse>> Handle(
        UpdateCrmOpportunityDatesCommand request,
        CancellationToken cancellationToken)
    {
        var updateResult = await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var opportunity = await opportunityRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == request.Id,
                cancellationToken: ct);

            if (opportunity == null)
                return AppResponse.Fail(MessageConstants.Crm.OpportunityNotFound, statusCode: HttpStatusCode.NotFound);

            if (request.ClosedAtSpecified)
            {
                if (opportunity.Stage.IsOpen())
                {
                    return AppResponse.Fail(
                        MessageConstants.Crm.OpportunityClosedAtRequiresClosedStage,
                        statusCode: HttpStatusCode.BadRequest);
                }

                if (!request.ClosedAt.HasValue)
                {
                    return AppResponse.Fail(
                        MessageConstants.Crm.OpportunityClosedAtRequired,
                        statusCode: HttpStatusCode.BadRequest);
                }
            }

            var newCreatedAtUtc = request.CreatedAtSpecified && request.CreatedAt.HasValue
                ? NormalizeToUtc(request.CreatedAt.Value)
                : opportunity.CreatedAt;

            var newClosedAt = request.ClosedAtSpecified
                ? request.ClosedAt
                : opportunity.ClosedAt;

            if (newClosedAt.HasValue && newCreatedAtUtc.HasValue)
            {
                var createdVnDate = DateOnly.FromDateTime(newCreatedAtUtc.Value.AddHours(7));
                if (newClosedAt.Value < createdVnDate)
                {
                    return AppResponse.Fail(
                        MessageConstants.Crm.OpportunityClosedAtBeforeCreatedAt,
                        statusCode: HttpStatusCode.BadRequest);
                }
            }

            if (request.CreatedAtSpecified && newCreatedAtUtc.HasValue)
                opportunity.CreatedAt = newCreatedAtUtc.Value;

            if (request.ExpectedCloseDateSpecified)
                opportunity.ExpectedCloseDate = request.ExpectedCloseDate;

            if (request.ClosedAtSpecified && newClosedAt.HasValue)
                opportunity.ClosedAt = newClosedAt.Value;

            opportunityRepository.Update(opportunity);

            // Keep initial and closing stage history timestamps aligned with the edited dates.
            if (request.CreatedAtSpecified || request.ClosedAtSpecified)
            {
                var histories = await stageHistoryRepository.GetAllAsync(
                    predicate: h => h.OpportunityId == opportunity.Id,
                    orderBy: q => q.OrderBy(h => h.Id),
                    cancellationToken: ct);

                if (request.CreatedAtSpecified && newCreatedAtUtc.HasValue)
                {
                    var initialHistory = histories.FirstOrDefault(h => h.FromStage == null)
                                         ?? histories.FirstOrDefault();
                    if (initialHistory != null)
                    {
                        initialHistory.ChangedAt = newCreatedAtUtc.Value;
                        stageHistoryRepository.Update(initialHistory);
                    }
                }

                if (request.ClosedAtSpecified && newClosedAt.HasValue)
                {
                    var closingHistory = histories.LastOrDefault(h => h.ToStage == opportunity.Stage);
                    if (closingHistory != null)
                    {
                        closingHistory.ChangedAt = DateTime.SpecifyKind(
                            newClosedAt.Value.ToDateTime(TimeOnly.MinValue).AddHours(-7),
                            DateTimeKind.Utc);
                        stageHistoryRepository.Update(closingHistory);
                    }
                }
            }

            if (request.ClosedAtSpecified && newClosedAt.HasValue && opportunity.Stage == CrmPipelineStage.CLOSED_WON)
            {
                var contract = await saasContractRepository.GetByOpportunityIdForUpdateAsync(opportunity.Id, ct);
                if (contract != null)
                {
                    contract.SignedAt = newClosedAt.Value;
                    saasContractRepository.Update(contract);
                }
            }

            if (request.CreatedAtSpecified && newCreatedAtUtc.HasValue && opportunity.LeadId.HasValue)
            {
                var lead = await leadRepository.FirstOrDefaultAsync(
                    predicate: l => l.Id == opportunity.LeadId.Value,
                    cancellationToken: ct);

                if (lead != null && lead.Status == Domain.Enums.CrmLeadStatus.CONVERTED)
                {
                    var siblingCreatedDates = await opportunityRepository.GetAllAsync(
                        selector: o => o.CreatedAt,
                        predicate: o => o.LeadId == lead.Id && o.Id != opportunity.Id && o.CreatedAt != null,
                        asNoTracking: true,
                        cancellationToken: ct);

                    var earliestUtc = siblingCreatedDates.Count > 0
                        ? siblingCreatedDates.Select(d => d!.Value).Append(newCreatedAtUtc.Value).Min()
                        : newCreatedAtUtc.Value;

                    lead.ConvertedAt = earliestUtc;
                    leadRepository.Update(lead);
                }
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

    internal static DateTime NormalizeToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value.AddHours(-7), DateTimeKind.Utc)
    };
}
