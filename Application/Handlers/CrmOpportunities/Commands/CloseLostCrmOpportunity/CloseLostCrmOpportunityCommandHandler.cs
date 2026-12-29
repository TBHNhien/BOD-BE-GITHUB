using System.Net;
using Application.Common.Localization;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmOpportunities.Commands.CloseLostCrmOpportunity;

public class CloseLostCrmOpportunityCommandHandler(
    ICrmOpportunityRepository opportunityRepository,
    ICrmOpportunityStageHistoryRepository stageHistoryRepository,
    ICurrentUserService currentUserService,
    IDateTimeService dateTimeService,
    IUnitOfWork unitOfWork
) : IRequestHandler<CloseLostCrmOpportunityCommand, AppResponse>
{
    public async Task<AppResponse> Handle(CloseLostCrmOpportunityCommand request, CancellationToken cancellationToken)
    {
        var opportunity = await opportunityRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == request.Id,
            cancellationToken: cancellationToken);

        if (opportunity == null)
            return AppResponse.Fail(L.Get("Crm_OpportunityNotFound"), statusCode: HttpStatusCode.NotFound);

        if (!opportunity.Stage.IsOpen())
            return AppResponse.Fail(L.Get("Crm_OpportunityAlreadyClosed"), statusCode: HttpStatusCode.Conflict);

        await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var now = dateTimeService.UtcNow;
            var fromStage = opportunity.Stage;

            opportunity.Stage = CrmPipelineStage.CLOSED_LOST;
            opportunity.Probability = 0;
            opportunity.ClosedAt = request.ClosedAt ?? DateOnly.FromDateTime(now);
            opportunity.LostReason = request.LostReason;
            opportunityRepository.Update(opportunity);

            stageHistoryRepository.Add(new CrmOpportunityStageHistory
            {
                OpportunityId = opportunity.Id,
                FromStage = fromStage,
                ToStage = CrmPipelineStage.CLOSED_LOST,
                ExpectedValue = opportunity.ExpectedValue,
                Probability = 0,
                ChangedByUserId = currentUserService.UserId,
                ChangedAt = now,
                Notes = request.LostReason
            });

            await opportunityRepository.SaveChangesAsync(ct);
        }, cancellationToken: cancellationToken);

        return AppResponse.Success(L.Get("Crm_OpportunityClosedLostSuccess"));
    }
}
