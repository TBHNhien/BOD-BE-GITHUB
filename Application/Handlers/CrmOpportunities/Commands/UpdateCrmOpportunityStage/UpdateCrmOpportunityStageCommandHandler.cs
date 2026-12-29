using System.Net;
using Application.Common.Extensions;
using Application.Common.Localization;
using Application.Common.Models;
using Application.Handlers.CrmOpportunities.Commands.CloseLostCrmOpportunity;
using Application.Handlers.CrmOpportunities.Commands.CloseWonCrmOpportunity;
using Application.Handlers.CrmOpportunities.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmOpportunities.Commands.UpdateCrmOpportunityStage;

public class UpdateCrmOpportunityStageCommandHandler(
    ICrmOpportunityRepository opportunityRepository,
    ICrmOpportunityStageHistoryRepository stageHistoryRepository,
    ICurrentUserService currentUserService,
    IDateTimeService dateTimeService,
    IUnitOfWork unitOfWork,
    IMediator mediator
) : IRequestHandler<UpdateCrmOpportunityStageCommand, AppResponse<UpdateCrmOpportunityStageResultDto>>
{
    public async Task<AppResponse<UpdateCrmOpportunityStageResultDto>> Handle(
        UpdateCrmOpportunityStageCommand request,
        CancellationToken cancellationToken)
    {
        if (request.Stage == CrmPipelineStage.CLOSED_WON)
        {
            var wonResponse = await mediator.Send(new CloseWonCrmOpportunityCommand
            {
                Id = request.Id,
                FinalValue = request.ExpectedValue,
                ClosedAt = request.ClosedAt,
                ProjectId = request.ProjectId,
                ProjectName = request.ProjectName,
                ProjectDescription = request.ProjectDescription,
                ProjectStartDate = request.ProjectStartDate,
                ManagerUserId = request.ManagerUserId,
                ProvinceId = request.ProvinceId,
                SaasSubscriptionId = request.SaasSubscriptionId,
                ProductId = request.ProductId,
                SaasCategoryId = request.SaasCategoryId,
                BillingCycle = request.BillingCycle,
                Mrr = request.Mrr,
                SaasStartDate = request.SaasStartDate,
                SaasEndDate = request.SaasEndDate,
                SaasStatus = request.SaasStatus,
                CustomerName = request.CustomerName,
                TaxCode = request.TaxCode,
                Notes = request.Notes
            }, cancellationToken);

            if (!wonResponse.Result || wonResponse.Data == null)
            {
                return AppResponse<UpdateCrmOpportunityStageResultDto>.Fail(
                    wonResponse.Message,
                    statusCode: (HttpStatusCode)wonResponse.StatusCode);
            }

            var won = wonResponse.Data;
            return AppResponse<UpdateCrmOpportunityStageResultDto>.Success(new UpdateCrmOpportunityStageResultDto
            {
                OpportunityId = won.OpportunityId,
                OpportunityCode = won.OpportunityCode,
                Stage = nameof(CrmPipelineStage.CLOSED_WON),
                StageLabel = CrmPipelineStage.CLOSED_WON.GetLocalizedDisplayLabel(),
                WorkflowStep = CrmPipelineStage.CLOSED_WON.ToWorkflowStep().ToString(),
                ExpectedValue = won.FinalValue,
                Probability = 100,
                ClosedAt = won.ClosedAt,
                PartnerId = won.PartnerId,
                PartnerCode = won.PartnerCode,
                PartnerName = won.PartnerName,
                PartnerStatus = won.PartnerStatus,
                PartnerCreated = won.PartnerCreated,
                PartnerActivated = won.PartnerActivated,
                ProjectId = won.ProjectId,
                ProjectCode = won.ProjectCode,
                ProjectName = won.ProjectName,
                ProjectCreated = won.ProjectCreated,
                NeedDescription = won.NeedDescription,
                NeedDescriptionLabel = won.NeedDescriptionLabel,
                SaasSubscriptionId = won.SaasSubscriptionId,
                SaasProductId = won.SaasProductId,
                SaasProductName = won.SaasProductName,
                SaasCategoryId = won.SaasCategoryId,
                SaasCategoryName = won.SaasCategoryName,
                SaasSubscriptionCreated = won.SaasSubscriptionCreated
            }, wonResponse.Message);
        }

        if (request.Stage == CrmPipelineStage.CLOSED_LOST)
        {
            var lostResponse = await mediator.Send(new CloseLostCrmOpportunityCommand
            {
                Id = request.Id,
                LostReason = request.LostReason ?? string.Empty,
                ClosedAt = request.ClosedAt
            }, cancellationToken);

            if (!lostResponse.Result)
            {
                return AppResponse<UpdateCrmOpportunityStageResultDto>.Fail(
                    lostResponse.Message,
                    statusCode: (HttpStatusCode)lostResponse.StatusCode);
            }

            var closedOpty = await opportunityRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == request.Id,
                asNoTracking: true,
                cancellationToken: cancellationToken);

            return AppResponse<UpdateCrmOpportunityStageResultDto>.Success(new UpdateCrmOpportunityStageResultDto
            {
                OpportunityId = request.Id,
                OpportunityCode = closedOpty?.Code ?? string.Empty,
                Stage = nameof(CrmPipelineStage.CLOSED_LOST),
                StageLabel = CrmPipelineStage.CLOSED_LOST.GetLocalizedDisplayLabel(),
                WorkflowStep = (closedOpty?.Stage ?? CrmPipelineStage.CLOSED_LOST).ToWorkflowStep().ToString(),
                ExpectedValue = closedOpty?.ExpectedValue ?? 0m,
                Probability = 0,
                ClosedAt = closedOpty?.ClosedAt,
                PartnerId = closedOpty?.PartnerId,
                ProjectId = closedOpty?.ProjectId,
                LostReason = closedOpty?.LostReason ?? request.LostReason
            }, lostResponse.Message);
        }

        var opportunity = await opportunityRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == request.Id,
            cancellationToken: cancellationToken);

        if (opportunity == null)
            return AppResponse<UpdateCrmOpportunityStageResultDto>.Fail(L.Get("Crm_OpportunityNotFound"), statusCode: HttpStatusCode.NotFound);

        if (!opportunity.Stage.IsOpen())
            return AppResponse<UpdateCrmOpportunityStageResultDto>.Fail(L.Get("Crm_OpportunityClosedCannotChangeStage"), statusCode: HttpStatusCode.Conflict);

        await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var fromStage = opportunity.Stage;
            var toStage = request.Stage;

            opportunity.Stage = toStage;
            opportunity.Probability = request.Probability ?? toStage.GetDefaultProbability();
            if (request.ExpectedValue.HasValue)
                opportunity.ExpectedValue = request.ExpectedValue.Value;

            opportunityRepository.Update(opportunity);

            stageHistoryRepository.Add(new CrmOpportunityStageHistory
            {
                OpportunityId = opportunity.Id,
                FromStage = fromStage,
                ToStage = toStage,
                ExpectedValue = opportunity.ExpectedValue,
                Probability = opportunity.Probability,
                ChangedByUserId = currentUserService.UserId,
                ChangedAt = dateTimeService.UtcNow,
                Notes = request.Notes
            });

            await opportunityRepository.SaveChangesAsync(ct);
        }, cancellationToken: cancellationToken);

        return AppResponse<UpdateCrmOpportunityStageResultDto>.Success(new UpdateCrmOpportunityStageResultDto
        {
            OpportunityId = opportunity.Id,
            OpportunityCode = opportunity.Code,
            Stage = opportunity.Stage.ToString(),
            StageLabel = opportunity.Stage.GetLocalizedDisplayLabel(),
            WorkflowStep = opportunity.Stage.ToWorkflowStep().ToString(),
            ExpectedValue = opportunity.ExpectedValue,
            Probability = opportunity.Probability,
            PartnerId = opportunity.PartnerId,
            ProjectId = opportunity.ProjectId
        }, L.Get("Crm_StageUpdatedSuccess"));
    }
}
