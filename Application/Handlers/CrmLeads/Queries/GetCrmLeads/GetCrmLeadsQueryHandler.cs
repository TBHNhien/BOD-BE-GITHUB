using Application.Common.Extensions;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.CrmAnalytics.DTOs;
using Application.Handlers.CrmLeads.DTOs;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmLeads.Queries.GetCrmLeads;

public class GetCrmLeadsQueryHandler(ICrmLeadRepository leadRepository)
    : IRequestHandler<GetCrmLeadsQuery, AppResponse<IPaginate<CrmLeadListItemResponse>>>
{
    public async Task<AppResponse<IPaginate<CrmLeadListItemResponse>>> Handle(
        GetCrmLeadsQuery request,
        CancellationToken cancellationToken)
    {
        var search = SearchNormalizer.BuildVietnameseTextSearchPredicate<CrmLead>(
            request.Q,
            x => x.Code,
            x => x.Name,
            x => x.CompanyName,
            x => x.ContactName,
            x => x.Email,
            x => x.NeedDescription);

        var needFilter = CrmLeadNeedTypeExtensions.Normalize(request.NeedDescription);

        var leads = await leadRepository.GetPagingListAsync(
            selector: x => new CrmLeadListItemResponse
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
                TotalExpectedValue = x.Opportunities
                    .Where(o => o.DeletedAt == null)
                    .Sum(o => (decimal?)o.ExpectedValue) ?? 0m,
                ConvertedAt = x.ConvertedAt ?? x.Opportunities
                    .Where(o => o.DeletedAt == null)
                    .OrderBy(o => o.CreatedAt)
                    .Select(o => o.CreatedAt)
                    .FirstOrDefault(),
                ConvertedOpportunityStage = x.Opportunities
                    .Where(o => o.DeletedAt == null)
                    .OrderBy(o => o.Stage == CrmPipelineStage.CLOSED_WON ? 0
                        : o.Stage == CrmPipelineStage.CLOSED_LOST ? 2 : 1)
                    .ThenByDescending(o => o.CreatedAt)
                    .Select(o => o.Stage.ToString())
                    .FirstOrDefault(),
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.LastModifiedAt
            },
            predicate: search.AndAlso(x =>
                (!request.Priority.HasValue || x.Priority == request.Priority.Value) &&
                (!request.Status.HasValue || x.Status == request.Status.Value) &&
                (!request.OnlyOpen || x.Status == CrmLeadStatus.NEW || x.Status == CrmLeadStatus.CONTACTED
                    || x.Status == CrmLeadStatus.QUALIFIED) &&
                (!request.Source.HasValue || x.Source == request.Source.Value) &&
                (needFilter == null || x.NeedDescription == needFilter) &&
                (!request.IndustryId.HasValue || x.IndustryId == request.IndustryId.Value ||
                 x.LeadIndustries.Any(li => li.IndustryId == request.IndustryId.Value)) &&
                (!request.OwnerUserId.HasValue || x.OwnerUserId == request.OwnerUserId.Value) &&
                (!request.PartnerId.HasValue || x.PartnerId == request.PartnerId.Value)),
            orderBy: q => OrderLeads(q, request.SortBy, request.SortDir),
            page: request.Page,
            size: request.PageSize,
            cancellationToken: cancellationToken);

        var leadIds = leads.Items.Select(x => x.Id).ToList();
        var industriesByLead = await leadRepository.GetIndustriesByLeadIdsAsync(leadIds, cancellationToken);

        foreach (var item in leads.Items)
        {
            item.NeedDescriptionLabel = LocalizedEnumExtensions.GetLocalizedDisplayLabel(item.NeedDescription);
            if (industriesByLead.TryGetValue(item.Id, out var list) && list.Count > 0)
            {
                item.Industries = list.Select(i => new CrmIndustryItemDto(i.Id, i.Code, i.Name)).ToList();
                item.IndustryIds = list.Select(i => i.Id).ToList();
            }
            else if (item.IndustryId.HasValue)
            {
                item.IndustryIds = [item.IndustryId.Value];
                if (!string.IsNullOrEmpty(item.IndustryName))
                    item.Industries = [new CrmIndustryItemDto(item.IndustryId.Value, string.Empty, item.IndustryName)];
            }
        }

        return AppResponse<IPaginate<CrmLeadListItemResponse>>.Success(leads);
    }

    private static IOrderedQueryable<CrmLead> OrderLeads(IQueryable<CrmLead> query, string sortBy, string sortDir)
    {
        var dir = sortDir?.Trim().ToLowerInvariant();
        var ordered = (sortBy?.Trim().ToLowerInvariant(), dir) switch
        {
            // Cao → Trung bình → Thấp; cùng tầng thì giá trị dự kiến lớn hơn, rồi Lead mới tạo hơn đứng trước.
            ("prioritytop", _) => query
                .OrderBy(x => x.Priority == CrmLeadPriority.HIGH ? 0 : x.Priority == CrmLeadPriority.MEDIUM ? 1 : 2)
                .ThenByDescending(x =>
                    x.Opportunities.Where(o => o.DeletedAt == null).Sum(o => (decimal?)o.ExpectedValue) ?? 0m)
                .ThenByDescending(x => x.CreatedAt),
            ("expectedvalue" or "totalexpectedvalue" or "value", "asc") => query.OrderBy(x =>
                x.Opportunities.Where(o => o.DeletedAt == null).Sum(o => (decimal?)o.ExpectedValue) ?? 0m),
            ("expectedvalue" or "totalexpectedvalue" or "value", _) => query.OrderByDescending(x =>
                x.Opportunities.Where(o => o.DeletedAt == null).Sum(o => (decimal?)o.ExpectedValue) ?? 0m),
            ("name", "asc") => query.OrderBy(x => x.Name == null).ThenBy(x => x.Name),
            ("name", _) => query.OrderBy(x => x.Name == null).ThenByDescending(x => x.Name),
            ("companyname", "asc") => query.OrderBy(x => x.CompanyName),
            ("companyname", _) => query.OrderByDescending(x => x.CompanyName),
            ("code", "asc") => query.OrderBy(x => x.Code),
            ("code", _) => query.OrderByDescending(x => x.Code),
            ("priority", "asc") => query.OrderBy(x => x.Priority),
            ("priority", _) => query.OrderByDescending(x => x.Priority),
            ("convertedat", "asc") => query.OrderBy(x => x.ConvertedAt == null).ThenBy(x => x.ConvertedAt),
            ("convertedat", _) => query.OrderBy(x => x.ConvertedAt == null).ThenByDescending(x => x.ConvertedAt),
            ("createdat", "asc") => query.OrderBy(x => x.CreatedAt == null).ThenBy(x => x.CreatedAt),
            ("createdat", _) => query.OrderBy(x => x.CreatedAt == null).ThenByDescending(x => x.CreatedAt),
            (_, "asc") => query.OrderBy(x => x.LastModifiedAt == null).ThenBy(x => x.LastModifiedAt),
            _ => query.OrderBy(x => x.LastModifiedAt == null).ThenByDescending(x => x.LastModifiedAt)
        };

        return ordered.ThenBy(x => x.Id);
    }
}
