using System.Net;
using Application.Common.Constants;
using Application.Common.Extensions;
using Application.Common.Models;
using Application.Handlers.CrmAnalytics.DTOs;
using Application.Handlers.CrmLeads.DTOs;
using Application.Handlers.Partners.DTOs;
using Application.Interfaces.Repositories.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmLeads.Queries.GetCrmLeadDetails;

public class GetCrmLeadDetailsQueryHandler(
    ICrmLeadRepository leadRepository,
    ICrmOpportunityRepository opportunityRepository,
    IPartnerContactRepository partnerContactRepository
) : IRequestHandler<GetCrmLeadDetailsQuery, AppResponse<CrmLeadDetailResponse>>
{
    public async Task<AppResponse<CrmLeadDetailResponse>> Handle(
        GetCrmLeadDetailsQuery request,
        CancellationToken cancellationToken)
    {
        var detail = await leadRepository.FirstOrDefaultAsync(
            selector: x => new CrmLeadDetailResponse
            {
                Id = x.Id,
                Code = x.Code,
                Name = x.Name,
                CompanyName = x.CompanyName,
                ContactName = x.ContactName,
                Email = x.Email,
                Phone = x.Phone,
                Source = x.Source.ToString(),
                NeedDescription = x.NeedDescription,
                IndustryId = x.IndustryId,
                IndustryName = x.Industry != null ? x.Industry.Name : null,
                Priority = x.Priority.ToString(),
                Status = x.Status.ToString(),
                OwnerUserId = x.OwnerUserId,
                OwnerName = x.OwnerUser != null
                    ? (((x.OwnerUser.LastName ?? "") + " " + (x.OwnerUser.FirstName ?? "")).Trim() != ""
                        ? ((x.OwnerUser.LastName ?? "") + " " + (x.OwnerUser.FirstName ?? "")).Trim()
                        : (x.OwnerUser.UserName ?? x.OwnerUser.Email))
                    : null,
                OwnerAvatarFileId = x.OwnerUser != null ? x.OwnerUser.AvatarId : null,
                PartnerId = x.PartnerId,
                PartnerCode = x.Partner != null ? x.Partner.Code : null,
                PartnerName = x.Partner != null ? x.Partner.Name : null,
                PartnerStatus = x.Partner != null ? x.Partner.Status : null,
                RepresentativeName = x.Partner != null ? x.Partner.RepresentativeName : null,
                Notes = x.Notes,
                ConvertedAt = x.ConvertedAt,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.LastModifiedAt
            },
            predicate: x => x.Id == request.Id,
            asNoTracking: true,
            cancellationToken: cancellationToken);

        if (detail == null)
            return AppResponse<CrmLeadDetailResponse>.Fail(MessageConstants.Crm.LeadNotFound, statusCode: HttpStatusCode.NotFound);

        detail.NeedDescriptionLabel = LocalizedEnumExtensions.GetLocalizedDisplayLabel(detail.NeedDescription);

        var industriesByLead = await leadRepository.GetIndustriesByLeadIdsAsync([detail.Id], cancellationToken);
        if (industriesByLead.TryGetValue(detail.Id, out var leadIndustries) && leadIndustries.Count > 0)
        {
            detail.Industries = leadIndustries.Select(i => new CrmIndustryItemDto(i.Id, i.Code, i.Name)).ToList();
            detail.IndustryIds = leadIndustries.Select(i => i.Id).ToList();
        }
        else if (detail.IndustryId.HasValue)
        {
            detail.IndustryIds = [detail.IndustryId.Value];
            if (!string.IsNullOrEmpty(detail.IndustryName))
                detail.Industries = [new CrmIndustryItemDto(detail.IndustryId.Value, string.Empty, detail.IndustryName)];
        }

        if (detail.PartnerId.HasValue)
        {
            var partnerContacts = await partnerContactRepository.GetByPartnerIdAsync(detail.PartnerId.Value, cancellationToken);
            detail.Contacts = partnerContacts
                .Select(c => new PartnerContactResponse(
                    c.Id, c.PartnerId, c.Name, c.Title, c.Phone, c.Email, c.Notes, c.CreatedAt, c.LastModifiedAt))
                .ToList();
        }

        var opportunities = await opportunityRepository.GetAllAsync(
            selector: o => new CrmLeadOpportunitySummaryDto
            {
                Id = o.Id,
                Code = o.Code,
                Name = o.Name,
                Stage = o.Stage.ToString(),
                ExpectedValue = o.ExpectedValue,
                Probability = o.Probability,
                CreatedAt = o.CreatedAt,
                ClosedAt = o.ClosedAt
            },
            predicate: o => o.LeadId == detail.Id,
            orderBy: q => q.OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id),
            asNoTracking: true,
            cancellationToken: cancellationToken);

        foreach (var opty in opportunities)
        {
            if (Enum.TryParse<CrmPipelineStage>(opty.Stage, out var parsed))
            {
                var normalizedStage = parsed.Normalize();
                opty.Stage = normalizedStage.ToString();
                opty.StageLabel = normalizedStage.GetLocalizedDisplayLabel();
            }
        }

        detail.TotalExpectedValue = opportunities.Sum(o => o.ExpectedValue);
        detail.ConvertedAt ??= opportunities
            .Where(o => o.CreatedAt.HasValue)
            .OrderBy(o => o.CreatedAt)
            .Select(o => o.CreatedAt)
            .FirstOrDefault();
        // Same rule as the lead list: CLOSED_WON first, then the newest open opportunity, CLOSED_LOST last.
        detail.ConvertedOpportunityStage = opportunities
            .OrderBy(o => o.Stage == nameof(CrmPipelineStage.CLOSED_WON) ? 0
                : o.Stage == nameof(CrmPipelineStage.CLOSED_LOST) ? 2 : 1)
            .ThenByDescending(o => o.CreatedAt)
            .Select(o => o.Stage)
            .FirstOrDefault();
        detail.Opportunities = opportunities;
        return AppResponse<CrmLeadDetailResponse>.Success(detail);
    }
}
