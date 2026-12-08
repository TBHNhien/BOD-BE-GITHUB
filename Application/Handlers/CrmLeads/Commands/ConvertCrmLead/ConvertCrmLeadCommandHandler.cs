using System.Net;
using Application.Common.Constants;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.CrmLeads.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmLeads.Commands.ConvertCrmLead;

public class ConvertCrmLeadCommandHandler(
    ICrmLeadRepository leadRepository,
    ICrmOpportunityRepository opportunityRepository,
    ICrmOpportunityStageHistoryRepository stageHistoryRepository,
    IPartnerRepository partnerRepository,
    IUserRepository userRepository,
    ICurrentUserService currentUserService,
    IDateTimeService dateTimeService,
    IUnitOfWork unitOfWork
) : IRequestHandler<ConvertCrmLeadCommand, AppResponse<ConvertCrmLeadResultDto>>
{
    public async Task<AppResponse<ConvertCrmLeadResultDto>> Handle(
        ConvertCrmLeadCommand request,
        CancellationToken cancellationToken)
    {
        var lead = await leadRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == request.LeadId,
            cancellationToken: cancellationToken);

        if (lead == null)
            return AppResponse<ConvertCrmLeadResultDto>.Fail(MessageConstants.Crm.LeadNotFound, statusCode: HttpStatusCode.NotFound);

        if (lead.Status == CrmLeadStatus.CONVERTED)
            return AppResponse<ConvertCrmLeadResultDto>.Fail(MessageConstants.Crm.LeadAlreadyConverted, statusCode: HttpStatusCode.Conflict);

        if (lead.Status == CrmLeadStatus.DISQUALIFIED)
            return AppResponse<ConvertCrmLeadResultDto>.Fail(MessageConstants.Crm.LeadDisqualifiedCannotConvert, statusCode: HttpStatusCode.Conflict);

        var partnerId = request.PartnerId ?? lead.PartnerId;
        if (!partnerId.HasValue || partnerId.Value == 0)
            return AppResponse<ConvertCrmLeadResultDto>.Fail(MessageConstants.Crm.CustomerRequired, statusCode: HttpStatusCode.BadRequest);

        if (!await partnerRepository.AnyAsync(p => p.Id == partnerId.Value && p.IsCustomer, cancellationToken))
            return AppResponse<ConvertCrmLeadResultDto>.Fail(MessageConstants.Crm.CustomerInvalid, statusCode: HttpStatusCode.BadRequest);

        var ownerUserId = request.OwnerUserId ?? lead.OwnerUserId ?? currentUserService.UserId;
        if (ownerUserId.HasValue &&
            !await userRepository.AnyAsync(u => u.Id == ownerUserId.Value, cancellationToken))
        {
            return AppResponse<ConvertCrmLeadResultDto>.Fail(MessageConstants.User.NotFound, statusCode: HttpStatusCode.BadRequest);
        }

        var opportunityName = string.IsNullOrWhiteSpace(request.OpportunityName)
            ? $"{lead.CompanyName} - {lead.NeedDescription}"
            : request.OpportunityName;
        if (opportunityName.Length > 250)
            opportunityName = opportunityName[..250];

        var initialStage = CrmPipelineStage.DISCOVERY;
        var probability = request.Probability ?? initialStage.GetDefaultProbability();

        return await unitOfWork.ExecuteWithCodeRetryAsync<CrmOpportunity, AppResponse<ConvertCrmLeadResultDto>>(async ct =>
        {
            var optyCode = await EntityCodeGenerator.GenerateAsync(
                "OP-" + lead.CompanyName,
                "OPTY",
                opportunityRepository.CodeExistsAsync,
                ct);

            if (optyCode == null)
            {
                return AppResponse<ConvertCrmLeadResultDto>.Fail(
                    MessageConstants.Crm.OpportunityCodeConflict,
                    statusCode: HttpStatusCode.Conflict);
            }

            var opportunity = new CrmOpportunity
            {
                Code = optyCode,
                Name = opportunityName,
                LeadId = lead.Id,
                PartnerId = partnerId,
                OpportunityType = request.OpportunityType,
                Stage = initialStage,
                ExpectedValue = request.ExpectedValue,
                Probability = probability,
                ExpectedCloseDate = request.ExpectedCloseDate,
                OwnerUserId = ownerUserId,
                Notes = request.Notes ?? lead.Notes
            };

            opportunityRepository.Add(opportunity);
            await opportunityRepository.SaveChangesAsync(ct);

            stageHistoryRepository.Add(new CrmOpportunityStageHistory
            {
                OpportunityId = opportunity.Id,
                FromStage = null,
                ToStage = initialStage,
                ExpectedValue = opportunity.ExpectedValue,
                Probability = opportunity.Probability,
                ChangedByUserId = currentUserService.UserId,
                ChangedAt = dateTimeService.UtcNow,
                Notes = $"Chuyển đổi từ Lead {lead.Code}"
            });

            lead.Status = CrmLeadStatus.CONVERTED;
            lead.PartnerId ??= partnerId;
            leadRepository.Update(lead);

            await opportunityRepository.SaveChangesAsync(ct);

            return AppResponse<ConvertCrmLeadResultDto>.Success(new ConvertCrmLeadResultDto
            {
                LeadId = lead.Id,
                LeadCode = lead.Code,
                OpportunityId = opportunity.Id,
                OpportunityCode = opportunity.Code,
                OpportunityName = opportunity.Name,
                Stage = opportunity.Stage.ToString(),
                WorkflowStep = opportunity.Stage.ToWorkflowStep().ToString()
            }, "Chuyển đổi Lead sang Opportunity thành công.");
        }, cancellationToken: cancellationToken);
    }
}
