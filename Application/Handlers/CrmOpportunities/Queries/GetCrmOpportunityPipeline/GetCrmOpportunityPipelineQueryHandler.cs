using Application.Common.Extensions;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.CrmOpportunities.DTOs;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmOpportunities.Queries.GetCrmOpportunityPipeline;

public class GetCrmOpportunityPipelineQueryHandler(ICrmOpportunityRepository opportunityRepository)
    : IRequestHandler<GetCrmOpportunityPipelineQuery, AppResponse<CrmOpportunityPipelineResponse>>
{
    public async Task<AppResponse<CrmOpportunityPipelineResponse>> Handle(
        GetCrmOpportunityPipelineQuery request,
        CancellationToken cancellationToken)
    {
        var openStages = CrmPipelineStageExtensions.OpenStages;
        var openStagesWithLegacy = CrmPipelineStageExtensions.OpenStagesWithLegacy;
        var search = SearchNormalizer.BuildVietnameseTextSearchPredicate<CrmOpportunity>(
            request.Q,
            x => x.Code,
            x => x.Name);

        var items = await opportunityRepository.GetAllAsync(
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
            predicate: search.AndAlso(x =>
                openStagesWithLegacy.Contains(x.Stage) &&
                (!request.OpportunityType.HasValue || x.OpportunityType == request.OpportunityType.Value) &&
                (!request.OwnerUserId.HasValue || x.OwnerUserId == request.OwnerUserId.Value)),
            orderBy: q => q.OrderByDescending(x => x.ExpectedValue).ThenByDescending(x => x.Id),
            asNoTracking: true,
            cancellationToken: cancellationToken);

        foreach (var item in items)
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

        var itemsByStage = items.ToLookup(x => x.Stage, StringComparer.OrdinalIgnoreCase);

        var columns = openStages
            .Select(stage =>
            {
                var stageItems = itemsByStage[stage.ToString()].ToList();
                return new CrmOpportunityPipelineColumnDto
                {
                    Stage = stage.ToString(),
                    StageLabel = stage.GetLocalizedDisplayLabel(),
                    WorkflowStep = stage.ToWorkflowStep().ToString(),
                    Count = stageItems.Count,
                    TotalValue = stageItems.Sum(i => i.ExpectedValue),
                    WeightedValue = stageItems.Sum(i => i.WeightedValue),
                    Items = stageItems
                };
            })
            .ToList();

        return AppResponse<CrmOpportunityPipelineResponse>.Success(new CrmOpportunityPipelineResponse
        {
            TotalOpenCount = items.Count,
            TotalPipelineValue = items.Sum(i => i.ExpectedValue),
            TotalWeightedValue = items.Sum(i => i.WeightedValue),
            Columns = columns
        });
    }
}
