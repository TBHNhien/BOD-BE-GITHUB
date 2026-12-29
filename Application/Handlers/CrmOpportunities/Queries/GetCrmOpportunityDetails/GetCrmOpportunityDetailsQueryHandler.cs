using System.Net;
using Application.Common.Extensions;
using Application.Common.Localization;
using Application.Common.Models;
using Application.Handlers.CrmOpportunities.DTOs;
using Application.Handlers.Partners.DTOs;
using Application.Interfaces.Repositories.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmOpportunities.Queries.GetCrmOpportunityDetails;

public class GetCrmOpportunityDetailsQueryHandler(
    ICrmOpportunityRepository opportunityRepository,
    ICrmOpportunityStageHistoryRepository stageHistoryRepository,
    IPartnerContactRepository partnerContactRepository
) : IRequestHandler<GetCrmOpportunityDetailsQuery, AppResponse<CrmOpportunityDetailResponse>>
{
    public async Task<AppResponse<CrmOpportunityDetailResponse>> Handle(
        GetCrmOpportunityDetailsQuery request,
        CancellationToken cancellationToken)
    {
        var detail = await opportunityRepository.FirstOrDefaultAsync(
            selector: x => new CrmOpportunityDetailResponse
            {
                Id = x.Id,
                Code = x.Code,
                Name = x.Name,
                LeadId = x.LeadId,
                LeadCode = x.Lead != null ? x.Lead.Code : null,
                LeadName = x.Lead != null ? x.Lead.Name : null,
                LeadCompanyName = x.Lead != null ? x.Lead.CompanyName : null,
                PartnerId = x.PartnerId,
                PartnerCode = x.Partner != null ? x.Partner.Code : null,
                PartnerName = x.Partner != null ? x.Partner.Name : null,
                RepresentativeName = x.Partner != null ? x.Partner.RepresentativeName : null,
                ProjectId = x.ProjectId,
                ProjectCode = x.Project != null ? x.Project.Code : null,
                ProjectName = x.Project != null ? x.Project.Name : null,
                SaasSubscriptionId = x.SaasSubscriptionId,
                SaasProductId = x.SaasSubscription != null ? x.SaasSubscription.ProductId : null,
                SaasProductName = x.SaasSubscription != null ? x.SaasSubscription.ProductName : null,
                SaasCategoryId = x.SaasSubscription != null ? x.SaasSubscription.SaasCategoryId : null,
                SaasCategoryName = x.SaasSubscription != null && x.SaasSubscription.SaasCategory != null ? x.SaasSubscription.SaasCategory.Name : null,
                SaasContractId = x.SaasContract != null && x.SaasContract.DeletedAt == null ? x.SaasContract.Id : null,
                Cost = x.Cost,
                CostNote = x.CostNote,
                NeedDescription = x.NeedDescription ?? (x.Lead != null && x.Lead.NeedDescription != "" ? x.Lead.NeedDescription : null),
                OpportunityType = x.OpportunityType.ToString(),
                Stage = x.Stage.ToString(),
                ExpectedValue = x.ExpectedValue,
                WeightedValue = Math.Round(x.ExpectedValue * x.Probability / 100m, 2),
                Probability = x.Probability,
                ExpectedCloseDate = x.ExpectedCloseDate,
                ClosedAt = x.ClosedAt,
                LostReason = x.LostReason,
                OwnerUserId = x.OwnerUserId,
                OwnerName = x.OwnerUser != null
                    ? (((x.OwnerUser.LastName ?? "") + " " + (x.OwnerUser.FirstName ?? "")).Trim() != ""
                        ? ((x.OwnerUser.LastName ?? "") + " " + (x.OwnerUser.FirstName ?? "")).Trim()
                        : (x.OwnerUser.UserName ?? x.OwnerUser.Email))
                    : null,
                OwnerAvatarFileId = x.OwnerUser != null ? x.OwnerUser.AvatarId : null,
                Notes = x.Notes,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.LastModifiedAt
            },
            predicate: x => x.Id == request.Id,
            asNoTracking: true,
            cancellationToken: cancellationToken);

        if (detail == null)
            return AppResponse<CrmOpportunityDetailResponse>.Fail(L.Get("Crm_OpportunityNotFound"), statusCode: HttpStatusCode.NotFound);

        detail.NeedDescription = CrmLeadNeedTypeExtensions.Normalize(detail.NeedDescription);
        detail.NeedDescriptionLabel = LocalizedEnumExtensions.GetLocalizedDisplayLabel(detail.NeedDescription);

        if (Enum.TryParse<CrmPipelineStage>(detail.Stage, out var parsed))
        {
            var normalizedStage = parsed.Normalize();
            detail.Stage = normalizedStage.ToString();
            detail.StageLabel = normalizedStage.GetLocalizedDisplayLabel();
            detail.WorkflowStep = normalizedStage.ToWorkflowStep().ToString();
        }

        if (detail.PartnerId.HasValue)
        {
            var partnerContacts = await partnerContactRepository.GetByPartnerIdAsync(detail.PartnerId.Value, cancellationToken);
            detail.Contacts = partnerContacts
                .Select(c => new PartnerContactResponse(
                    c.Id, c.PartnerId, c.Name, c.Title, c.Phone, c.Email, c.Notes, c.CreatedAt, c.LastModifiedAt))
                .ToList();
        }

        detail.StageHistories = await stageHistoryRepository.GetAllAsync(
            selector: h => new CrmOpportunityStageHistoryResponse
            {
                Id = h.Id,
                FromStage = h.FromStage != null ? h.FromStage.ToString() : null,
                ToStage = h.ToStage.ToString(),
                ExpectedValue = h.ExpectedValue,
                Probability = h.Probability,
                ChangedByUserId = h.ChangedByUserId,
                ChangedByName = h.ChangedByUser != null
                    ? (((h.ChangedByUser.LastName ?? "") + " " + (h.ChangedByUser.FirstName ?? "")).Trim() != ""
                        ? ((h.ChangedByUser.LastName ?? "") + " " + (h.ChangedByUser.FirstName ?? "")).Trim()
                        : (h.ChangedByUser.UserName ?? h.ChangedByUser.Email))
                    : null,
                ChangedAt = h.ChangedAt,
                Notes = h.Notes
            },
            predicate: h => h.OpportunityId == detail.Id,
            orderBy: q => q.OrderByDescending(h => h.ChangedAt).ThenByDescending(h => h.Id),
            asNoTracking: true,
            cancellationToken: cancellationToken);

        foreach (var history in detail.StageHistories)
        {
            if (history.FromStage != null && Enum.TryParse<CrmPipelineStage>(history.FromStage, out var parsedFrom))
                history.FromStage = parsedFrom.Normalize().ToString();
            if (Enum.TryParse<CrmPipelineStage>(history.ToStage, out var parsedTo))
                history.ToStage = parsedTo.Normalize().ToString();
        }

        return AppResponse<CrmOpportunityDetailResponse>.Success(detail);
    }
}
