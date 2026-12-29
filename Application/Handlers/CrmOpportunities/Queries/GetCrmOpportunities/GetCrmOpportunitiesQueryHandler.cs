using Application.Common.Extensions;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.CrmOpportunities.DTOs;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmOpportunities.Queries.GetCrmOpportunities;

public class GetCrmOpportunitiesQueryHandler(ICrmOpportunityRepository opportunityRepository)
    : IRequestHandler<GetCrmOpportunitiesQuery, AppResponse<IPaginate<CrmOpportunityListItemResponse>>>
{
    public async Task<AppResponse<IPaginate<CrmOpportunityListItemResponse>>> Handle(
        GetCrmOpportunitiesQuery request,
        CancellationToken cancellationToken)
    {
#pragma warning disable CS0618
        var requestedStage = request.Stage?.Normalize();
        var matchDiscoveryWithLegacy = requestedStage == CrmPipelineStage.DISCOVERY;
#pragma warning restore CS0618
        var normalizedNeed = CrmLeadNeedTypeExtensions.Normalize(request.NeedDescription);
        var search = SearchNormalizer.BuildVietnameseTextSearchPredicate<CrmOpportunity>(
            request.Q,
            x => x.Code,
            x => x.Name);

        var result = await opportunityRepository.GetPagingListAsync(
            selector: x => new CrmOpportunityListItemResponse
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
                OwnerUserId = x.OwnerUserId,
                OwnerName = x.OwnerUser != null
                    ? (((x.OwnerUser.LastName ?? "") + " " + (x.OwnerUser.FirstName ?? "")).Trim() != ""
                        ? ((x.OwnerUser.LastName ?? "") + " " + (x.OwnerUser.FirstName ?? "")).Trim()
                        : (x.OwnerUser.UserName ?? x.OwnerUser.Email))
                    : null,
                OwnerAvatarFileId = x.OwnerUser != null ? x.OwnerUser.AvatarId : null,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.LastModifiedAt
            },
#pragma warning disable CS0618
            predicate: search.AndAlso(x =>
                (!requestedStage.HasValue || (matchDiscoveryWithLegacy
                    ? (x.Stage == CrmPipelineStage.DISCOVERY || x.Stage == CrmPipelineStage.EVALUATION)
                    : x.Stage == requestedStage.Value)) &&
#pragma warning restore CS0618
                (!request.OpportunityType.HasValue || x.OpportunityType == request.OpportunityType.Value) &&
                (normalizedNeed == null ||
                    (x.NeedDescription != null && x.NeedDescription.ToUpper() == normalizedNeed) ||
                    (x.NeedDescription == null && x.Lead != null && x.Lead.NeedDescription.ToUpper() == normalizedNeed)) &&
                (!request.OwnerUserId.HasValue || x.OwnerUserId == request.OwnerUserId.Value) &&
                (!request.PartnerId.HasValue || x.PartnerId == request.PartnerId.Value) &&
                (!request.LeadId.HasValue || x.LeadId == request.LeadId.Value)),
            orderBy: q => OrderOpportunities(q, request.SortBy, request.SortDir),
            page: request.Page,
            size: request.PageSize,
            cancellationToken: cancellationToken);

        foreach (var item in result.Items)
        {
            item.NeedDescription = CrmLeadNeedTypeExtensions.Normalize(item.NeedDescription);
            item.NeedDescriptionLabel = LocalizedEnumExtensions.GetLocalizedDisplayLabel(item.NeedDescription);
            if (Enum.TryParse<CrmPipelineStage>(item.Stage, out var parsed))
            {
                var normalizedStage = parsed.Normalize();
                item.Stage = normalizedStage.ToString();
                item.StageLabel = normalizedStage.GetLocalizedDisplayLabel();
                item.WorkflowStep = normalizedStage.ToWorkflowStep().ToString();
            }
        }

        return AppResponse<IPaginate<CrmOpportunityListItemResponse>>.Success(result);
    }

    private static IOrderedQueryable<CrmOpportunity> OrderOpportunities(
        IQueryable<CrmOpportunity> query, string sortBy, string sortDir)
    {
        var dir = sortDir?.Trim().ToLowerInvariant();
        var ordered = (sortBy?.Trim().ToLowerInvariant(), dir) switch
        {
            ("name", "asc") => query.OrderBy(x => x.Name),
            ("name", _) => query.OrderByDescending(x => x.Name),
            ("expectedvalue", "asc") => query.OrderBy(x => x.ExpectedValue),
            ("expectedvalue", _) => query.OrderByDescending(x => x.ExpectedValue),
            ("probability", "asc") => query.OrderBy(x => x.Probability),
            ("probability", _) => query.OrderByDescending(x => x.Probability),
            ("expectedclosedate", "asc") => query.OrderBy(x => x.ExpectedCloseDate == null).ThenBy(x => x.ExpectedCloseDate),
            ("expectedclosedate", _) => query.OrderBy(x => x.ExpectedCloseDate == null).ThenByDescending(x => x.ExpectedCloseDate),
            ("createdat", "asc") => query.OrderBy(x => x.CreatedAt == null).ThenBy(x => x.CreatedAt),
            ("createdat", _) => query.OrderBy(x => x.CreatedAt == null).ThenByDescending(x => x.CreatedAt),
            (_, "asc") => query.OrderBy(x => x.LastModifiedAt == null).ThenBy(x => x.LastModifiedAt),
            _ => query.OrderBy(x => x.LastModifiedAt == null).ThenByDescending(x => x.LastModifiedAt)
        };

        return ordered.ThenBy(x => x.Id);
    }
}
