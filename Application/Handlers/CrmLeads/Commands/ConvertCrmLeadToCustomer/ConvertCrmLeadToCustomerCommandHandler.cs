using System.Net;
using Application.Common.Extensions;
using Application.Common.Helpers;
using Application.Common.Localization;
using Application.Common.Models;
using Application.Handlers.CrmLeads.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmLeads.Commands.ConvertCrmLeadToCustomer;

public class ConvertCrmLeadToCustomerCommandHandler(
    ICrmLeadRepository leadRepository,
    ICrmOpportunityRepository opportunityRepository,
    ICrmOpportunityStageHistoryRepository stageHistoryRepository,
    IPartnerRepository partnerRepository,
    IPartnerContactRepository partnerContactRepository,
    IProjectRepository projectRepository,
    IUserRepository userRepository,
    ICurrentUserService currentUserService,
    IDateTimeService dateTimeService,
    IUnitOfWork unitOfWork
) : IRequestHandler<ConvertCrmLeadToCustomerCommand, AppResponse<ConvertCrmLeadToCustomerResultDto>>
{
    public Task<AppResponse<ConvertCrmLeadToCustomerResultDto>> Handle(
        ConvertCrmLeadToCustomerCommand request,
        CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var lead = await leadRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == request.LeadId,
                cancellationToken: ct);

            if (lead == null)
                return AppResponse<ConvertCrmLeadToCustomerResultDto>.Fail(L.Get("Crm_LeadNotFound"), statusCode: HttpStatusCode.NotFound);

            if (lead.Status == CrmLeadStatus.CONVERTED)
                return AppResponse<ConvertCrmLeadToCustomerResultDto>.Fail(L.Get("Crm_LeadAlreadyConverted"), statusCode: HttpStatusCode.Conflict);

            if (lead.Status == CrmLeadStatus.DISQUALIFIED)
                return AppResponse<ConvertCrmLeadToCustomerResultDto>.Fail(L.Get("Crm_LeadDisqualifiedCannotConvert"), statusCode: HttpStatusCode.Conflict);

            var ownerUserId = request.OwnerUserId ?? lead.OwnerUserId ?? currentUserService.UserId;
            if (request.OwnerUserId.HasValue &&
                !await userRepository.AnyAsync(u => u.Id == request.OwnerUserId.Value, ct))
            {
                return AppResponse<ConvertCrmLeadToCustomerResultDto>.Fail(L.Get("Crm_OwnerUserNotExist"), statusCode: HttpStatusCode.BadRequest);
            }

            if (request.ProjectId.HasValue)
            {
                if (!await projectRepository.AnyAsync(p => p.Id == request.ProjectId.Value, ct))
                    return AppResponse<ConvertCrmLeadToCustomerResultDto>.Fail(L.Get("Crm_ProjectIdNotFound"), statusCode: HttpStatusCode.BadRequest);

                var projectLinkedElsewhere = await opportunityRepository.AnyAsync(
                    o => o.ProjectId == request.ProjectId.Value,
                    ct);
                if (projectLinkedElsewhere)
                    return AppResponse<ConvertCrmLeadToCustomerResultDto>.Fail(L.Get("Crm_ProjectAlreadyLinkedToOpportunity"), statusCode: HttpStatusCode.Conflict);
            }

            var targetPartnerId = request.PartnerId ?? lead.PartnerId;
            Partner? partner = null;
            if (targetPartnerId.HasValue)
            {
                partner = await partnerRepository.FirstOrDefaultAsync(
                    predicate: p => p.Id == targetPartnerId.Value,
                    cancellationToken: ct);

                if (partner == null)
                    return AppResponse<ConvertCrmLeadToCustomerResultDto>.Fail(L.Get("Crm_PartnerIdNotFound"), statusCode: HttpStatusCode.BadRequest);
            }

            var now = dateTimeService.UtcNow;
            var closedDate = request.ClosedAt ?? DateOnly.FromDateTime(now);
            var partnerCreated = false;

            var leadIndustryIds = await leadRepository.GetIndustryIdsAsync(lead.Id, ct);
            if (leadIndustryIds.Count == 0 && lead.IndustryId.HasValue)
                leadIndustryIds = [lead.IndustryId.Value];

            if (partner == null)
            {
                var customerName = string.IsNullOrWhiteSpace(request.CustomerName)
                    ? lead.CompanyName.Trim()
                    : request.CustomerName.Trim();
                if (customerName.Length > 200)
                    customerName = customerName[..200];

                var partnerCode = await EntityCodeGenerator.GenerateAsync(
                    customerName,
                    "CUST",
                    partnerRepository.CodeExistsAsync,
                    ct);

                if (partnerCode == null)
                {
                    return AppResponse<ConvertCrmLeadToCustomerResultDto>.Fail(
                        L.Get("Crm_CannotGenerateCustomerCode"),
                        statusCode: HttpStatusCode.Conflict);
                }

                partner = new Partner
                {
                    Code = partnerCode,
                    Name = customerName,
                    PartnerType = "CUSTOMER",
                    TaxCode = TrimOptional(request.TaxCode),
                    Email = lead.Email,
                    Phone = lead.Phone,
                    Address = TrimOptional(request.Address),
                    Notes = TrimOptional(request.Notes) ?? lead.Notes,
                    Status = "ACTIVE",
                    IsCustomer = true,
                    OnboardedDate = closedDate,
                    IndustryId = leadIndustryIds.Count > 0 ? leadIndustryIds[0] : lead.IndustryId,
                    OwnerUserId = ownerUserId
                };

                partnerRepository.Add(partner);
                await partnerRepository.SaveChangesAsync(ct);
                if (leadIndustryIds.Count > 0)
                {
                    await partnerRepository.SyncIndustriesAsync(partner.Id, leadIndustryIds, ct);
                    await partnerRepository.SaveChangesAsync(ct);
                }
                if (!string.IsNullOrWhiteSpace(lead.ContactName))
                {
                    partnerContactRepository.Add(new PartnerContact
                    {
                        PartnerId = partner.Id,
                        Name = lead.ContactName.Trim(),
                        Email = TrimOptional(lead.Email),
                        Phone = TrimOptional(lead.Phone)
                    });
                    await partnerContactRepository.SaveChangesAsync(ct);
                }
                partnerCreated = true;
            }
            else
            {
                partner.IsCustomer = true;
                if (string.Equals(partner.Status, "DRAFT", StringComparison.OrdinalIgnoreCase))
                    partner.Status = "ACTIVE";
                partner.OnboardedDate ??= closedDate;
                partner.OwnerUserId ??= ownerUserId;
                partner.IndustryId ??= leadIndustryIds.Count > 0 ? leadIndustryIds[0] : lead.IndustryId;
                if (!string.IsNullOrWhiteSpace(request.TaxCode))
                    partner.TaxCode = request.TaxCode.Trim();
                if (!string.IsNullOrWhiteSpace(request.Address))
                    partner.Address = request.Address.Trim();

                if (string.Equals(partner.PartnerType, "PARTNER", StringComparison.OrdinalIgnoreCase))
                    partner.PartnerType = "BOTH";

                partnerRepository.Update(partner);
                if (leadIndustryIds.Count > 0)
                {
                    var existingPartnerIndustries = await partnerRepository.GetIndustryIdsAsync(partner.Id, ct);
                    if (existingPartnerIndustries.Count == 0)
                        await partnerRepository.SyncIndustriesAsync(partner.Id, leadIndustryIds, ct);
                }
            }

            var needLabel = LocalizedEnumExtensions.GetLocalizedDisplayLabel(lead.NeedDescription);
            var opportunityName = !string.IsNullOrWhiteSpace(lead.Name)
                ? lead.Name
                : (string.IsNullOrWhiteSpace(needLabel)
                    ? lead.CompanyName
                    : $"{lead.CompanyName} - {needLabel}");
            if (opportunityName.Length > 250)
                opportunityName = opportunityName[..250];

            var optyCode = await EntityCodeGenerator.GenerateAsync(
                "OP-" + partner.Code,
                "OPTY",
                opportunityRepository.CodeExistsAsync,
                ct);

            if (optyCode == null)
            {
                return AppResponse<ConvertCrmLeadToCustomerResultDto>.Fail(
                    L.Get("Crm_CannotGenerateOpportunityCode"),
                    statusCode: HttpStatusCode.Conflict);
            }

            var opportunity = new CrmOpportunity
            {
                Code = optyCode,
                Name = opportunityName,
                LeadId = lead.Id,
                PartnerId = partner.Id,
                ProjectId = request.ProjectId,
                NeedDescription = CrmLeadNeedTypeExtensions.Normalize(lead.NeedDescription),
                OpportunityType = request.OpportunityType,
                Stage = CrmPipelineStage.CLOSED_WON,
                ExpectedValue = request.FinalValue,
                Probability = 100,
                ExpectedCloseDate = closedDate,
                ClosedAt = closedDate,
                OwnerUserId = ownerUserId,
                Notes = TrimOptional(request.Notes) ?? lead.Notes
            };

            opportunityRepository.Add(opportunity);
            await opportunityRepository.SaveChangesAsync(ct);

            stageHistoryRepository.Add(new CrmOpportunityStageHistory
            {
                OpportunityId = opportunity.Id,
                FromStage = null,
                ToStage = CrmPipelineStage.CLOSED_WON,
                ExpectedValue = request.FinalValue,
                Probability = 100,
                ChangedByUserId = currentUserService.UserId,
                ChangedAt = now,
                Notes = TrimOptional(request.Notes) ?? L.Get("Crm_DirectConvertLeadToCustomerNote", lead.Code, partner.Code)
            });

            lead.Name = opportunity.Name;
            lead.Status = CrmLeadStatus.CONVERTED;
            lead.ConvertedAt = now;
            lead.PartnerId = partner.Id;
            leadRepository.Update(lead);

            await opportunityRepository.SaveChangesAsync(ct);

            return AppResponse<ConvertCrmLeadToCustomerResultDto>.Success(new ConvertCrmLeadToCustomerResultDto
            {
                LeadId = lead.Id,
                LeadCode = lead.Code,
                OpportunityId = opportunity.Id,
                OpportunityCode = opportunity.Code,
                OpportunityName = opportunity.Name,
                Stage = opportunity.Stage.ToString(),
                PartnerId = partner.Id,
                PartnerCode = partner.Code,
                PartnerName = partner.Name,
                PartnerCreated = partnerCreated,
                ProjectId = opportunity.ProjectId,
                FinalValue = request.FinalValue,
                ClosedAt = closedDate,
                ConvertedAt = now
            }, L.Get("Crm_ConvertLeadToCustomerSuccess"));
        }, cancellationToken: cancellationToken);

    private static string? TrimOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
