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

        var partner = await partnerRepository.FirstOrDefaultAsync(
            predicate: p => p.Id == partnerId.Value && p.IsCustomer,
            cancellationToken: cancellationToken);

        if (partner == null)
            return AppResponse<ConvertCrmLeadResultDto>.Fail(MessageConstants.Crm.CustomerInvalid, statusCode: HttpStatusCode.BadRequest);

        var ownerUserId = request.OwnerUserId ?? lead.OwnerUserId ?? currentUserService.UserId;
        if (ownerUserId.HasValue &&
            !await userRepository.AnyAsync(u => u.Id == ownerUserId.Value, cancellationToken))
        {
            return AppResponse<ConvertCrmLeadResultDto>.Fail(MessageConstants.User.NotFound, statusCode: HttpStatusCode.BadRequest);
        }

        var needLabel = CrmLeadNeedTypeExtensions.GetDisplayLabel(lead.NeedDescription);
        var defaultOptyName = string.IsNullOrWhiteSpace(needLabel)
            ? lead.CompanyName
            : $"{lead.CompanyName} - {needLabel}";
        var opportunityName = string.IsNullOrWhiteSpace(request.OpportunityName)
            ? defaultOptyName
            : request.OpportunityName;
        if (opportunityName.Length > 250)
            opportunityName = opportunityName[..250];

        var initialStage = CrmPipelineStage.DISCOVERY;
        var probability = request.Probability ?? initialStage.GetDefaultProbability();
        var today = DateOnly.FromDateTime(dateTimeService.UtcNow);

        return await unitOfWork.ExecuteWithCodeRetryAsync<CrmOpportunity, AppResponse<ConvertCrmLeadResultDto>>(async ct =>
        {
            var partnerActivated = false;
            if (string.Equals(partner.Status, "DRAFT", StringComparison.OrdinalIgnoreCase))
            {
                partner.Status = "ACTIVE";
                partner.IsCustomer = true;
                partner.OnboardedDate ??= today;
                partner.OwnerUserId ??= ownerUserId;
                partner.IndustryId ??= lead.IndustryId;
                partnerRepository.Update(partner);
                partnerActivated = true;
            }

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
                PartnerId = partner.Id,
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
            lead.PartnerId = partner.Id;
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
                WorkflowStep = opportunity.Stage.ToWorkflowStep().ToString(),
                PartnerId = partner.Id,
                PartnerCode = partner.Code,
                PartnerName = partner.Name,
                PartnerStatus = partner.Status,
                PartnerActivated = partnerActivated
            }, MessageConstants.MessageResponse.Success);
        }, cancellationToken: cancellationToken);
    }
}
