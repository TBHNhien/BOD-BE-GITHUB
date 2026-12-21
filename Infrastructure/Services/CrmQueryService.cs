using Application.Handlers.Projects.Services;
using Application.Common.Helpers;
using Application.Handlers.CrmAnalytics.DTOs;
using Application.Handlers.CrmAnalytics.Queries.GetCrmFunnel;
using Application.Handlers.CrmAnalytics.Queries.GetCrmStatusBreakdown;
using Application.Handlers.CrmCustomers.Queries.GetCrmCustomerPortfolio;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;
using Infrastructure.EntityFrameworkCore;
using Infrastructure.Paginate;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services;

public class CrmQueryService(
    MebiCoreDbContext dbContext,
    IDateTimeService dateTimeService
) : ICrmQueryService
{
    public async Task<CrmFunnelResponse> GetFunnelAsync(
        GetCrmFunnelQuery query,
        CancellationToken cancellationToken = default)
    {
        DateTime? fromUtc = query.FromDate?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        DateTime? toUtc = query.ToDate?.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        var leadsQuery = dbContext.CrmLeads.AsNoTracking().AsQueryable();
        if (fromUtc.HasValue) leadsQuery = leadsQuery.Where(x => x.CreatedAt >= fromUtc.Value);
        if (toUtc.HasValue) leadsQuery = leadsQuery.Where(x => x.CreatedAt <= toUtc.Value);
        if (query.OwnerUserId.HasValue) leadsQuery = leadsQuery.Where(x => x.OwnerUserId == query.OwnerUserId.Value);
        if (query.IndustryId.HasValue) leadsQuery = leadsQuery.Where(x => x.IndustryId == query.IndustryId.Value);

        var leadStatuses = await leadsQuery.Select(x => x.Status).ToListAsync(cancellationToken);
        var totalLeadCount = leadStatuses.Count;
        var convertedLeadCount = leadStatuses.Count(s => s == CrmLeadStatus.CONVERTED);
        var leadCount = totalLeadCount;

        var optysQuery = dbContext.CrmOpportunities.AsNoTracking().AsQueryable();
        if (fromUtc.HasValue) optysQuery = optysQuery.Where(x => x.CreatedAt >= fromUtc.Value);
        if (toUtc.HasValue) optysQuery = optysQuery.Where(x => x.CreatedAt <= toUtc.Value);
        if (query.OwnerUserId.HasValue) optysQuery = optysQuery.Where(x => x.OwnerUserId == query.OwnerUserId.Value);
        if (query.IndustryId.HasValue)
        {
            optysQuery = optysQuery.Where(x =>
                (x.Partner != null && x.Partner.IndustryId == query.IndustryId.Value) ||
                (x.Lead != null && x.Lead.IndustryId == query.IndustryId.Value));
        }

        var opportunities = await optysQuery
            .Select(x => new
            {
                x.Stage,
                x.ExpectedValue,
                x.Probability,
                HasActiveProject = x.ProjectId != null && x.Project != null && x.Project.DeletedAt == null,
                HasActiveSaasSubscription = x.SaasSubscriptionId != null && x.SaasSubscription != null && x.SaasSubscription.DeletedAt == null
            })
            .ToListAsync(cancellationToken);

        var totalOpportunityCount = opportunities.Count;
        var wonOpportunities = opportunities.Where(o => o.Stage == CrmPipelineStage.CLOSED_WON).ToList();
        var wonProjectCount = wonOpportunities.Count(o => o.HasActiveProject);
        var wonSaasCount = wonOpportunities.Count(o => o.HasActiveSaasSubscription);
        var lostCount = opportunities.Count(o => o.Stage == CrmPipelineStage.CLOSED_LOST);
        var openOpportunities = opportunities.Where(o => o.Stage.IsOpen()).ToList();
        var opportunityCount = totalOpportunityCount;

        var customersQuery = dbContext.Partners
            .AsNoTracking()
            .Where(p => p.IsCustomer && p.Status.ToUpper() != "DRAFT");
        if (query.OwnerUserId.HasValue) customersQuery = customersQuery.Where(p => p.OwnerUserId == query.OwnerUserId.Value);
        if (query.IndustryId.HasValue) customersQuery = customersQuery.Where(p => p.IndustryId == query.IndustryId.Value);

        var customerCount = await customersQuery.CountAsync(cancellationToken);

        var newCustomerQuery = customersQuery;
        if (query.FromDate.HasValue)
            newCustomerQuery = newCustomerQuery.Where(p => p.OnboardedDate >= query.FromDate.Value);
        if (query.ToDate.HasValue)
            newCustomerQuery = newCustomerQuery.Where(p => p.OnboardedDate <= query.ToDate.Value);
        var newCustomerCount = query.FromDate.HasValue || query.ToDate.HasValue
            ? await newCustomerQuery.CountAsync(cancellationToken)
            : customerCount;

        var leadToOptyRate = totalLeadCount > 0
            ? Math.Round((decimal)convertedLeadCount / totalLeadCount * 100m, 1)
            : 0m;

        var optyToCustomerRate = totalOpportunityCount > 0
            ? Math.Round((decimal)wonOpportunities.Count / totalOpportunityCount * 100m, 1)
            : 0m;

        var optyToProjectRate = totalOpportunityCount > 0
            ? Math.Round((decimal)wonProjectCount / totalOpportunityCount * 100m, 1)
            : 0m;

        var stageBreakdowns = CrmPipelineStageExtensions.OpenStages
            .Select(stage =>
            {
                var stageOptys = openOpportunities.Where(o => o.Stage.Normalize() == stage).ToList();
                return new CrmFunnelStageDto
                {
                    Stage = stage.ToString(),
                    StageLabel = stage.GetDisplayLabel(),
                    WorkflowStep = stage.ToWorkflowStep().ToString(),
                    Count = stageOptys.Count,
                    TotalValue = stageOptys.Sum(o => o.ExpectedValue),
                    WeightedValue = stageOptys.Sum(o => Math.Round(o.ExpectedValue * o.Probability / 100m, 2))
                };
            })
            .ToList();

        // Monthly trend (T1..T12 of trendYear, default current Vietnam year; Won counts use ClosedAt ?? CreatedAt)
        var vietnamToday = DateOnly.FromDateTime(dateTimeService.UtcNow.AddHours(7));
        var trendYear = Math.Clamp(query.Year ?? query.ToDate?.Year ?? query.FromDate?.Year ?? vietnamToday.Year, 2000, 2100);
        var trendStart = new DateOnly(trendYear, 1, 1);
        var trendEnd = new DateOnly(trendYear, 12, 31);
        if (query.FromDate.HasValue && query.FromDate.Value > trendStart)
            trendStart = query.FromDate.Value;
        if (query.ToDate.HasValue && query.ToDate.Value < trendEnd)
            trendEnd = query.ToDate.Value;

        var leadCountsByMonth = new int[13];
        var optyCountsByMonth = new int[13];
        var wonCountsByMonth = new int[13];
        var wonProjectCountsByMonth = new int[13];
        var wonSaasCountsByMonth = new int[13];

        if (trendStart <= trendEnd)
        {
            var trendStartUtc = trendStart.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc).AddHours(-7);
            var trendEndUtc = trendEnd.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc).AddHours(-7);

            var monthlyLeadsQuery = dbContext.CrmLeads
                .AsNoTracking()
                .Where(x => x.CreatedAt != null && x.CreatedAt >= trendStartUtc && x.CreatedAt <= trendEndUtc);
            if (query.OwnerUserId.HasValue)
                monthlyLeadsQuery = monthlyLeadsQuery.Where(x => x.OwnerUserId == query.OwnerUserId.Value);
            if (query.IndustryId.HasValue)
                monthlyLeadsQuery = monthlyLeadsQuery.Where(x => x.IndustryId == query.IndustryId.Value);

            var monthlyLeadDates = await monthlyLeadsQuery
                .Select(x => x.CreatedAt!.Value)
                .ToListAsync(cancellationToken);

            foreach (var createdUtc in monthlyLeadDates)
            {
                var createdVn = DateOnly.FromDateTime(createdUtc.AddHours(7));
                if (createdVn >= trendStart && createdVn <= trendEnd)
                    leadCountsByMonth[createdVn.Month]++;
            }

            var monthlyOptysQuery = dbContext.CrmOpportunities
                .AsNoTracking()
                .Where(x =>
                    (x.CreatedAt != null && x.CreatedAt >= trendStartUtc && x.CreatedAt <= trendEndUtc) ||
                    (x.Stage == CrmPipelineStage.CLOSED_WON && x.ClosedAt != null && x.ClosedAt >= trendStart && x.ClosedAt <= trendEnd));
            if (query.OwnerUserId.HasValue)
                monthlyOptysQuery = monthlyOptysQuery.Where(x => x.OwnerUserId == query.OwnerUserId.Value);
            if (query.IndustryId.HasValue)
            {
                monthlyOptysQuery = monthlyOptysQuery.Where(x =>
                    (x.Partner != null && x.Partner.IndustryId == query.IndustryId.Value) ||
                    (x.Lead != null && x.Lead.IndustryId == query.IndustryId.Value));
            }

            var monthlyOptys = await monthlyOptysQuery
                .Select(x => new
                {
                    x.Stage,
                    x.CreatedAt,
                    x.ClosedAt,
                    HasActiveProject = x.ProjectId != null && x.Project != null && x.Project.DeletedAt == null,
                    HasActiveSaasSubscription = x.SaasSubscriptionId != null && x.SaasSubscription != null && x.SaasSubscription.DeletedAt == null
                })
                .ToListAsync(cancellationToken);

            foreach (var op in monthlyOptys)
            {
                DateOnly? createdVn = op.CreatedAt.HasValue
                    ? DateOnly.FromDateTime(op.CreatedAt.Value.AddHours(7))
                    : null;

                if (createdVn.HasValue && createdVn.Value >= trendStart && createdVn.Value <= trendEnd)
                    optyCountsByMonth[createdVn.Value.Month]++;

                if (op.Stage == CrmPipelineStage.CLOSED_WON)
                {
                    var wonDate = op.ClosedAt ?? createdVn;
                    if (wonDate.HasValue && wonDate.Value >= trendStart && wonDate.Value <= trendEnd)
                    {
                        wonCountsByMonth[wonDate.Value.Month]++;
                        if (op.HasActiveProject)
                            wonProjectCountsByMonth[wonDate.Value.Month]++;
                        if (op.HasActiveSaasSubscription)
                            wonSaasCountsByMonth[wonDate.Value.Month]++;
                    }
                }
            }
        }

        var monthlyTrend = new List<CrmFunnelMonthlyPointDto>(12);
        for (var month = 1; month <= 12; month++)
        {
            monthlyTrend.Add(new CrmFunnelMonthlyPointDto
            {
                Month = month,
                Label = $"T{month}",
                LeadCount = leadCountsByMonth[month],
                OpportunityCount = optyCountsByMonth[month],
                WonOpportunityCount = wonCountsByMonth[month],
                WonProjectCount = wonProjectCountsByMonth[month],
                WonSaasCount = wonSaasCountsByMonth[month]
            });
        }

        var monthlyLeadTotal = monthlyTrend.Sum(x => x.LeadCount);
        var monthlyOptyTotal = monthlyTrend.Sum(x => x.OpportunityCount);
        var monthlyWonTotal = monthlyTrend.Sum(x => x.WonOpportunityCount);
        var monthlySummary = new CrmFunnelMonthlySummaryDto
        {
            Year = trendYear,
            LeadCount = monthlyLeadTotal,
            LeadPercentage = monthlyLeadTotal > 0 ? 100m : 0m,
            OpportunityCount = monthlyOptyTotal,
            OpportunityPercentage = CalculatePercentage(monthlyOptyTotal, monthlyLeadTotal),
            WonOpportunityCount = monthlyWonTotal,
            WonPercentage = CalculatePercentage(monthlyWonTotal, monthlyLeadTotal),
            WonProjectCount = monthlyTrend.Sum(x => x.WonProjectCount),
            WonSaasCount = monthlyTrend.Sum(x => x.WonSaasCount)
        };

        return new CrmFunnelResponse
        {
            FromDate = query.FromDate,
            ToDate = query.ToDate,
            LeadCount = leadCount,
            ConvertedLeadCount = convertedLeadCount,
            OpportunityCount = opportunityCount,
            WonOpportunityCount = wonOpportunities.Count,
            WonProjectCount = wonProjectCount,
            WonSaasCount = wonSaasCount,
            LostOpportunityCount = lostCount,
            CustomerCount = customerCount,
            NewCustomerCount = newCustomerCount,
            LeadToOpportunityRate = leadToOptyRate,
            OpportunityToCustomerRate = optyToCustomerRate,
            OpportunityToProjectRate = optyToProjectRate,
            OpenPipelineCount = openOpportunities.Count,
            TotalPipelineValue = openOpportunities.Sum(o => o.ExpectedValue),
            WeightedPipelineValue = openOpportunities.Sum(o => Math.Round(o.ExpectedValue * o.Probability / 100m, 2)),
            WonValue = wonOpportunities.Sum(o => o.ExpectedValue),
            StageBreakdowns = stageBreakdowns,
            TrendYear = trendYear,
            MonthlySummary = monthlySummary,
            MonthlyTrend = monthlyTrend
        };
    }

    public async Task<CrmStatusBreakdownResponse> GetStatusBreakdownAsync(
        GetCrmStatusBreakdownQuery query,
        CancellationToken cancellationToken = default)
    {
        DateTime? fromUtc = query.FromDate?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        DateTime? toUtc = query.ToDate?.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        // 1. Lead status counts
        var leadsQuery = dbContext.CrmLeads.AsNoTracking().AsQueryable();
        if (fromUtc.HasValue) leadsQuery = leadsQuery.Where(x => x.CreatedAt >= fromUtc.Value);
        if (toUtc.HasValue) leadsQuery = leadsQuery.Where(x => x.CreatedAt <= toUtc.Value);
        if (query.OwnerUserId.HasValue) leadsQuery = leadsQuery.Where(x => x.OwnerUserId == query.OwnerUserId.Value);
        if (query.IndustryId.HasValue) leadsQuery = leadsQuery.Where(x => x.IndustryId == query.IndustryId.Value);

        var leadCountsByStatus = await leadsQuery
            .GroupBy(x => x.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count, cancellationToken);

        var totalLeads = leadCountsByStatus.Values.Sum();
        var orderedLeadStatuses = new[]
        {
            (CrmLeadStatus.NEW, "Mới Tiếp Nhận"),
            (CrmLeadStatus.CONTACTED, "Đã Liên Hệ"),
            (CrmLeadStatus.QUALIFIED, "Đủ Điều Kiện"),
            (CrmLeadStatus.DISQUALIFIED, "Không Phù Hợp"),
            (CrmLeadStatus.CONVERTED, "Đã Chuyển Đổi")
        };

        var leadItems = orderedLeadStatuses
            .Select(item =>
            {
                var count = leadCountsByStatus.GetValueOrDefault(item.Item1);
                return new CrmStatusCountItemDto
                {
                    Status = item.Item1.ToString(),
                    Label = item.Item2,
                    Count = count,
                    Percentage = CalculatePercentage(count, totalLeads)
                };
            })
            .ToList();

        // 2. Opportunity stage counts + total expected value
        var optysQuery = dbContext.CrmOpportunities.AsNoTracking().AsQueryable();
        if (fromUtc.HasValue) optysQuery = optysQuery.Where(x => x.CreatedAt >= fromUtc.Value);
        if (toUtc.HasValue) optysQuery = optysQuery.Where(x => x.CreatedAt <= toUtc.Value);
        if (query.OwnerUserId.HasValue) optysQuery = optysQuery.Where(x => x.OwnerUserId == query.OwnerUserId.Value);
        if (query.IndustryId.HasValue)
        {
            optysQuery = optysQuery.Where(x =>
                (x.Partner != null && x.Partner.IndustryId == query.IndustryId.Value) ||
                (x.Lead != null && x.Lead.IndustryId == query.IndustryId.Value));
        }

        var rawOptyStatsByStage = await optysQuery
            .GroupBy(x => x.Stage)
            .Select(g => new { Stage = g.Key, Count = g.Count(), TotalValue = g.Sum(x => x.ExpectedValue) })
            .ToListAsync(cancellationToken);

        var optyStatsByStage = rawOptyStatsByStage
            .GroupBy(x => x.Stage.Normalize())
            .ToDictionary(
                g => g.Key,
                g => new { Count = g.Sum(x => x.Count), TotalValue = g.Sum(x => x.TotalValue) });

        var totalOpportunities = optyStatsByStage.Values.Sum(x => x.Count);
        var totalOpportunityValue = optyStatsByStage.Values.Sum(x => x.TotalValue);
        var orderedStages = new[]
        {
            CrmPipelineStage.DISCOVERY,
            CrmPipelineStage.PROPOSAL,
            CrmPipelineStage.QUOTATION,
            CrmPipelineStage.NEGOTIATION,
            CrmPipelineStage.CLOSED_WON,
            CrmPipelineStage.CLOSED_LOST
        };

        var opportunityItems = orderedStages
            .Select(stage =>
            {
                var stat = optyStatsByStage.GetValueOrDefault(stage);
                var count = stat?.Count ?? 0;
                return new CrmOpportunityStageCountItemDto
                {
                    Status = stage.ToString(),
                    Label = stage.GetDisplayLabel(),
                    Count = count,
                    Percentage = CalculatePercentage(count, totalOpportunities),
                    TotalValue = stat?.TotalValue ?? 0m
                };
            })
            .ToList();

        // 3. Customer status counts (official Partners where IsCustomer = true, excluding DRAFT)
        var customersQuery = dbContext.Partners
            .AsNoTracking()
            .Where(p => p.IsCustomer && p.Status.ToUpper() != "DRAFT");
        if (query.FromDate.HasValue) customersQuery = customersQuery.Where(p => p.OnboardedDate >= query.FromDate.Value);
        if (query.ToDate.HasValue) customersQuery = customersQuery.Where(p => p.OnboardedDate <= query.ToDate.Value);
        if (query.OwnerUserId.HasValue) customersQuery = customersQuery.Where(p => p.OwnerUserId == query.OwnerUserId.Value);
        if (query.IndustryId.HasValue) customersQuery = customersQuery.Where(p => p.IndustryId == query.IndustryId.Value);

        var rawCustomerStatuses = await customersQuery
            .GroupBy(p => p.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var normalizedCustomerCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rawCustomerStatuses)
        {
            var key = string.IsNullOrWhiteSpace(row.Status) ? "UNKNOWN" : row.Status.Trim().ToUpperInvariant();
            if (key == "DRAFT")
                continue;
            normalizedCustomerCounts[key] = normalizedCustomerCounts.GetValueOrDefault(key) + row.Count;
        }

        var totalCustomers = normalizedCustomerCounts.Values.Sum();
        var customerItems = new List<CrmStatusCountItemDto>
        {
            BuildCustomerStatusItem("ACTIVE", "Đang Hoạt Động", normalizedCustomerCounts.GetValueOrDefault("ACTIVE"), totalCustomers),
            BuildCustomerStatusItem("INACTIVE", "Ngưng Hoạt Động", normalizedCustomerCounts.GetValueOrDefault("INACTIVE"), totalCustomers)
        };

        var extraStatuses = normalizedCustomerCounts
            .Where(kv => !kv.Key.Equals("ACTIVE", StringComparison.OrdinalIgnoreCase)
                         && !kv.Key.Equals("INACTIVE", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(kv => kv.Value)
            .ThenBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase);

        foreach (var extra in extraStatuses)
        {
            customerItems.Add(BuildCustomerStatusItem(extra.Key, extra.Key, extra.Value, totalCustomers));
        }

        return new CrmStatusBreakdownResponse
        {
            FromDate = query.FromDate,
            ToDate = query.ToDate,
            Leads = new CrmLeadStatusBreakdownDto
            {
                Total = totalLeads,
                Items = leadItems
            },
            Opportunities = new CrmOpportunityStageBreakdownDto
            {
                Total = totalOpportunities,
                TotalValue = totalOpportunityValue,
                Items = opportunityItems
            },
            Customers = new CrmCustomerStatusBreakdownDto
            {
                Total = totalCustomers,
                Items = customerItems
            }
        };
    }

    private static decimal CalculatePercentage(int count, int total) =>
        total > 0 ? Math.Round((decimal)count / total * 100m, 1) : 0m;

    private static CrmStatusCountItemDto BuildCustomerStatusItem(string status, string label, int count, int total) =>
        new()
        {
            Status = status,
            Label = label,
            Count = count,
            Percentage = CalculatePercentage(count, total)
        };

    public async Task<CrmCustomerPortfolioResponse> GetCustomerPortfolioAsync(
        GetCrmCustomerPortfolioQuery query,
        CancellationToken cancellationToken = default)
    {
        var year = query.Year ?? dateTimeService.UtcNow.Year;
        var yearStart = new DateOnly(year, 1, 1);
        var yearEnd = new DateOnly(year, 12, 31);

        var baseQuery = dbContext.Partners.AsNoTracking().AsQueryable();
        if (query.IsCustomer.HasValue)
            baseQuery = baseQuery.Where(p => p.IsCustomer == query.IsCustomer.Value);
        if (query.IsDigitalTransformation.HasValue)
            baseQuery = baseQuery.Where(p => p.IsDigitalTransformation == query.IsDigitalTransformation.Value);
        if (query.ProvinceId.HasValue)
            baseQuery = baseQuery.Where(p => p.ProvinceId == query.ProvinceId.Value);
        if (query.IndustryId.HasValue)
            baseQuery = baseQuery.Where(p =>
                p.IndustryId == query.IndustryId.Value ||
                p.PartnerIndustries.Any(pi => pi.IndustryId == query.IndustryId.Value));
        if (query.OwnerUserId.HasValue)
            baseQuery = baseQuery.Where(p => p.OwnerUserId == query.OwnerUserId.Value);
        if (!string.IsNullOrWhiteSpace(query.Status))
            baseQuery = baseQuery.Where(p => p.Status == query.Status.Trim());
        if (query.ExcludeDraft == true)
            baseQuery = baseQuery.Where(p => p.Status.ToUpper() != "DRAFT");

        var search = SearchNormalizer.BuildVietnameseTextSearchPredicate<Partner>(
            query.Q,
            p => p.Code,
            p => p.Name,
            p => p.TaxCode,
            p => p.Email);
        baseQuery = baseQuery.Where(search);

        var allFilteredCustomerIds = await baseQuery.Select(p => p.Id).ToListAsync(cancellationToken);
        var totalCustomers = allFilteredCustomerIds.Count;
        var newCustomersInPeriod = await baseQuery
            .CountAsync(p => p.OnboardedDate != null && p.OnboardedDate >= yearStart && p.OnboardedDate <= yearEnd, cancellationToken);

        // Compute annual revenue across all matching customers (primary CustomerPartnerId + ProjectPartners + non-project won opportunities).
        var secondaryProjectLinks = allFilteredCustomerIds.Count == 0
            ? []
            : await dbContext.ProjectPartners
                .AsNoTracking()
                .Where(pp => allFilteredCustomerIds.Contains(pp.PartnerId)
                             && pp.Project.DeletedAt == null
                             && pp.Project.Status != nameof(ProjectStatus.CANCELLED))
                .Select(pp => new { pp.PartnerId, pp.ProjectId, pp.Project.StartDate })
                .ToListAsync(cancellationToken);

        var primaryProjectLinks = allFilteredCustomerIds.Count == 0
            ? []
            : await dbContext.Projects
                .AsNoTracking()
                .Where(p => p.CustomerPartnerId != null
                            && allFilteredCustomerIds.Contains(p.CustomerPartnerId.Value)
                            && p.DeletedAt == null
                            && p.Status != nameof(ProjectStatus.CANCELLED))
                .Select(p => new { PartnerId = p.CustomerPartnerId!.Value, ProjectId = p.Id, p.StartDate })
                .ToListAsync(cancellationToken);

        var customerProjectLinks = primaryProjectLinks
            .Concat(secondaryProjectLinks)
            .GroupBy(x => new { x.PartnerId, x.ProjectId })
            .Select(g => g.First())
            .ToList();

        var allProjectIds = customerProjectLinks.Select(x => x.ProjectId).Distinct().ToList();
        var projectContracts = await dbContext.ProjectContracts.AsNoTracking().Include(c => c.ValueReports)
            .Where(c => allProjectIds.Contains(c.Id)).ToListAsync(cancellationToken);
        var latestRevenueByProject = projectContracts.ToDictionary(c => c.Id, c => ProjectContractTerms.Resolve(c, yearEnd > DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)) ? DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)) : yearEnd).ContractValue);

        var wonNonProjectOptys = allFilteredCustomerIds.Count == 0
            ? []
            : await dbContext.CrmOpportunities
                .AsNoTracking()
                .Where(o => o.PartnerId != null
                            && allFilteredCustomerIds.Contains(o.PartnerId.Value)
                            && o.Stage == CrmPipelineStage.CLOSED_WON
                            && o.ProjectId == null)
                .Select(o => new { PartnerId = o.PartnerId!.Value, o.ExpectedValue, o.ClosedAt })
                .ToListAsync(cancellationToken);

        var openStages = CrmPipelineStageExtensions.OpenStagesWithLegacy;
        var openCrossSellCount = allFilteredCustomerIds.Count == 0
            ? 0
            : await dbContext.CrmOpportunities
                .AsNoTracking()
                .CountAsync(o => o.PartnerId != null
                                 && allFilteredCustomerIds.Contains(o.PartnerId.Value)
                                 && openStages.Contains(o.Stage)
                                 && (o.OpportunityType == CrmOpportunityType.CROSS_SELL || o.OpportunityType == CrmOpportunityType.UPSELL),
                    cancellationToken);

        var annualProjectRevenue = customerProjectLinks
            .Where(l => l.StartDate >= yearStart && l.StartDate <= yearEnd)
            .Select(l => l.ProjectId)
            .Distinct()
            .Aggregate((decimal?)0, (total, pid) => total + latestRevenueByProject.GetValueOrDefault(pid));

        var annualNonProjectWon = wonNonProjectOptys
            .Where(o => o.ClosedAt.HasValue && o.ClosedAt.Value >= yearStart && o.ClosedAt.Value <= yearEnd)
            .Sum(o => o.ExpectedValue);

        // Paged customer rows
        var pagedPartners = await baseQuery
            .OrderByDescending(p => p.OnboardedDate.HasValue)
            .ThenByDescending(p => p.OnboardedDate)
            .ThenBy(p => p.Name)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(p => new CrmCustomerPortfolioItemDto
            {
                Id = p.Id,
                Code = p.Code,
                Name = p.Name,
                LogoFileId = p.LogoFileId,
                PartnerType = p.PartnerType,
                IsCustomer = p.IsCustomer,
                IsDigitalTransformation = p.IsDigitalTransformation,
                ProvinceId = p.ProvinceId,
                ProvinceCode = p.Province != null ? p.Province.Code : null,
                ProvinceName = p.Province != null ? p.Province.Name : null,
                TaxCode = p.TaxCode,
                ContactName = p.ContactName,
                Email = p.Email,
                Phone = p.Phone,
                Status = p.Status,
                OnboardedDate = p.OnboardedDate,
                IndustryId = p.IndustryId,
                IndustryName = p.Industry != null ? p.Industry.Name : null,
                OwnerUserId = p.OwnerUserId,
                OwnerName = p.OwnerUser != null
                    ? (((p.OwnerUser.LastName ?? "") + " " + (p.OwnerUser.FirstName ?? "")).Trim() != ""
                        ? ((p.OwnerUser.LastName ?? "") + " " + (p.OwnerUser.FirstName ?? "")).Trim()
                        : (p.OwnerUser.UserName ?? p.OwnerUser.Email))
                    : null
            })
            .ToListAsync(cancellationToken);

        var pageIds = pagedPartners.Select(p => p.Id).ToList();
        if (pageIds.Count > 0)
        {
            var subscriptionProductLinks = await dbContext.SaasSubscriptions
                .AsNoTracking()
                .Where(s => s.PartnerId != null
                            && pageIds.Contains(s.PartnerId.Value)
                            && s.DeletedAt == null
                            && s.ProductId != null
                            && s.Product != null
                            && s.Product.DeletedAt == null)
                .Select(s => new { PartnerId = s.PartnerId!.Value, ProductId = s.ProductId!.Value })
                .Distinct()
                .ToListAsync(cancellationToken);

            var legacyProductLinks = await dbContext.ProductPartners
                .AsNoTracking()
                .Where(pp => pageIds.Contains(pp.PartnerId) && pp.Product.DeletedAt == null)
                .Select(pp => new { pp.PartnerId, pp.ProductId })
                .Distinct()
                .ToListAsync(cancellationToken);

            var productCounts = subscriptionProductLinks
                .Concat(legacyProductLinks)
                .Distinct()
                .GroupBy(x => x.PartnerId)
                .ToDictionary(g => g.Key, g => g.Count());

            var openOptyCounts = (await dbContext.CrmOpportunities
                .AsNoTracking()
                .Where(o => o.PartnerId != null && pageIds.Contains(o.PartnerId.Value) && openStages.Contains(o.Stage))
                .GroupBy(o => o.PartnerId!.Value)
                .Select(g => new { PartnerId = g.Key, Count = g.Count() })
                .ToListAsync(cancellationToken))
                .ToDictionary(x => x.PartnerId, x => x.Count);

            var projectsByPartner = customerProjectLinks
                .Where(l => pageIds.Contains(l.PartnerId))
                .GroupBy(l => l.PartnerId)
                .ToDictionary(g => g.Key, g => g.Select(x => x.ProjectId).Distinct().ToList());

            var wonByPartner = wonNonProjectOptys
                .Where(o => pageIds.Contains(o.PartnerId))
                .GroupBy(o => o.PartnerId)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.ExpectedValue));

            var partnerIndustriesByPartner = (await dbContext.PartnerIndustries
                .AsNoTracking()
                .Where(pi => pageIds.Contains(pi.PartnerId) && pi.Industry.DeletedAt == null)
                .OrderBy(pi => pi.Industry.Name).ThenBy(pi => pi.IndustryId)
                .Select(pi => new { pi.PartnerId, pi.IndustryId, pi.Industry.Code, pi.Industry.Name })
                .ToListAsync(cancellationToken))
                .GroupBy(x => x.PartnerId)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(x => new CrmIndustryItemDto(x.IndustryId, x.Code, x.Name)).ToList());

            foreach (var item in pagedPartners)
            {
                if (partnerIndustriesByPartner.TryGetValue(item.Id, out var indList) && indList.Count > 0)
                {
                    item.Industries = indList;
                    item.IndustryIds = indList.Select(i => i.Id).ToList();
                }
                else if (item.IndustryId.HasValue)
                {
                    item.IndustryIds = [item.IndustryId.Value];
                    if (!string.IsNullOrEmpty(item.IndustryName))
                        item.Industries = [new CrmIndustryItemDto(item.IndustryId.Value, string.Empty, item.IndustryName)];
                }

                projectsByPartner.TryGetValue(item.Id, out var projIds);
                projIds ??= [];
                item.ProjectCount = projIds.Count;
                item.SaasProductCount = productCounts.GetValueOrDefault(item.Id, 0);
                item.OpenOpportunityCount = openOptyCounts.GetValueOrDefault(item.Id, 0);
                item.TotalRevenue = projIds.Aggregate((decimal?)0, (total, pid) => total + latestRevenueByProject.GetValueOrDefault(pid))
                                    + wonByPartner.GetValueOrDefault(item.Id, 0m);
            }
        }

        var paginate = new Paginate<CrmCustomerPortfolioItemDto>
        {
            Page = query.Page,
            Size = query.PageSize,
            Total = totalCustomers,
            TotalPages = (int)Math.Ceiling(totalCustomers / (double)query.PageSize),
            Items = pagedPartners
        };

        return new CrmCustomerPortfolioResponse
        {
            Year = year,
            TotalCustomers = totalCustomers,
            NewCustomersInPeriod = newCustomersInPeriod,
            AnnualRevenue = annualProjectRevenue + annualNonProjectWon,
            OpenCrossSellCount = openCrossSellCount,
            Customers = paginate
        };
    }

    public async Task<CrmCustomer360Response?> GetCustomer360Async(
        ulong customerId,
        CancellationToken cancellationToken = default)
    {
        var customer = await dbContext.Partners
            .AsNoTracking()
            .Where(p => p.Id == customerId)
            .Select(p => new CrmCustomer360Response
            {
                Id = p.Id,
                Code = p.Code,
                Name = p.Name,
                LogoFileId = p.LogoFileId,
                PartnerType = p.PartnerType,
                IsCustomer = p.IsCustomer,
                IsDigitalTransformation = p.IsDigitalTransformation,
                ProvinceId = p.ProvinceId,
                ProvinceCode = p.Province != null ? p.Province.Code : null,
                ProvinceName = p.Province != null ? p.Province.Name : null,
                TaxCode = p.TaxCode,
                ContactName = p.ContactName,
                Email = p.Email,
                Phone = p.Phone,
                Address = p.Address,
                Notes = p.Notes,
                Status = p.Status,
                OnboardedDate = p.OnboardedDate,
                IndustryId = p.IndustryId,
                IndustryName = p.Industry != null ? p.Industry.Name : null,
                OwnerUserId = p.OwnerUserId,
                OwnerName = p.OwnerUser != null
                    ? (((p.OwnerUser.LastName ?? "") + " " + (p.OwnerUser.FirstName ?? "")).Trim() != ""
                        ? ((p.OwnerUser.LastName ?? "") + " " + (p.OwnerUser.FirstName ?? "")).Trim()
                        : (p.OwnerUser.UserName ?? p.OwnerUser.Email))
                    : null
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (customer == null)
            return null;

        var customerIndustries = await dbContext.PartnerIndustries
            .AsNoTracking()
            .Where(pi => pi.PartnerId == customerId && pi.Industry.DeletedAt == null)
            .OrderBy(pi => pi.Industry.Name).ThenBy(pi => pi.IndustryId)
            .Select(pi => new CrmIndustryItemDto(pi.IndustryId, pi.Industry.Code, pi.Industry.Name))
            .ToListAsync(cancellationToken);

        if (customerIndustries.Count > 0)
        {
            customer.Industries = customerIndustries;
            customer.IndustryIds = customerIndustries.Select(i => i.Id).ToList();
        }
        else if (customer.IndustryId.HasValue)
        {
            customer.IndustryIds = [customer.IndustryId.Value];
            if (!string.IsNullOrEmpty(customer.IndustryName))
                customer.Industries = [new CrmIndustryItemDto(customer.IndustryId.Value, string.Empty, customer.IndustryName)];
        }

        var primaryProjects = await dbContext.Projects
            .AsNoTracking()
            .Where(p => p.CustomerPartnerId == customerId && p.DeletedAt == null)
            .OrderByDescending(p => p.StartDate)
            .Select(p => new CrmCustomerProjectDto
            {
                ProjectId = p.Id,
                Code = p.Code,
                Name = p.Name,
                Status = p.Status,
                ScheduleStatus = p.ScheduleStatus,
                ProgressPercent = p.ProgressPercent,
                RelationType = "CUSTOMER",
                StartDate = p.StartDate,
                PlannedEndDate = p.PlannedEndDate
            })
            .ToListAsync(cancellationToken);

        var secondaryProjects = await dbContext.ProjectPartners
            .AsNoTracking()
            .Where(pp => pp.PartnerId == customerId && pp.Project.DeletedAt == null)
            .OrderByDescending(pp => pp.Project.StartDate)
            .Select(pp => new CrmCustomerProjectDto
            {
                ProjectId = pp.ProjectId,
                Code = pp.Project.Code,
                Name = pp.Project.Name,
                Status = pp.Project.Status,
                ScheduleStatus = pp.Project.ScheduleStatus,
                ProgressPercent = pp.Project.ProgressPercent,
                RelationType = pp.RelationType,
                StartDate = pp.Project.StartDate,
                PlannedEndDate = pp.Project.PlannedEndDate
            })
            .ToListAsync(cancellationToken);

        var primaryIds = primaryProjects.Select(p => p.ProjectId).ToHashSet();
        var projectLinks = primaryProjects
            .Concat(secondaryProjects.Where(p => !primaryIds.Contains(p.ProjectId)))
            .OrderByDescending(p => p.StartDate)
            .ThenByDescending(p => p.ProjectId)
            .ToList();

        var projectIds = projectLinks.Select(p => p.ProjectId).Distinct().ToList();
        if (projectIds.Count > 0)
        {
            var contracts = await dbContext.ProjectContracts.AsNoTracking().Where(c => projectIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.ContractValue, cancellationToken);
            foreach (var proj in projectLinks) proj.ContractRevenue = contracts.GetValueOrDefault(proj.ProjectId);
        }

        customer.Projects = projectLinks;

        var subscriptionProducts = (await dbContext.SaasSubscriptions
            .AsNoTracking()
            .Where(s => s.PartnerId == customerId
                        && s.DeletedAt == null
                        && s.ProductId != null
                        && s.Product != null
                        && s.Product.DeletedAt == null)
            .Select(s => new
            {
                ProductId = s.ProductId!.Value,
                s.Product!.Code,
                s.Product!.Name,
                s.Product!.PricingModel,
                s.Status,
                s.StartDate,
                s.Id
            })
            .ToListAsync(cancellationToken))
            .GroupBy(x => x.ProductId)
            .Select(g =>
            {
                var best = g
                    .OrderByDescending(x => x.Status.IsOperational())
                    .ThenByDescending(x => x.StartDate)
                    .ThenByDescending(x => x.Id)
                    .First();
                return new CrmCustomerSaasProductDto
                {
                    ProductId = best.ProductId,
                    Code = best.Code,
                    Name = best.Name,
                    PricingModel = best.PricingModel,
                    Status = best.Status.ToString(),
                    RelationType = "SUBSCRIPTION"
                };
            })
            .ToList();

        var legacySaasProducts = await dbContext.ProductPartners
            .AsNoTracking()
            .Where(pp => pp.PartnerId == customerId && pp.Product.DeletedAt == null)
            .Select(pp => new CrmCustomerSaasProductDto
            {
                ProductId = pp.ProductId,
                Code = pp.Product.Code,
                Name = pp.Product.Name,
                PricingModel = pp.Product.PricingModel,
                Status = pp.Product.Status,
                RelationType = pp.RelationType
            })
            .ToListAsync(cancellationToken);

        var subscriptionProductIds = subscriptionProducts.Select(p => p.ProductId).ToHashSet();
        customer.SaasProducts = subscriptionProducts
            .Concat(legacySaasProducts.Where(p => !subscriptionProductIds.Contains(p.ProductId)))
            .OrderBy(p => p.Name)
            .ThenBy(p => p.ProductId)
            .ToList();

        var opportunities = await dbContext.CrmOpportunities
            .AsNoTracking()
            .Where(o => o.PartnerId == customerId)
            .OrderByDescending(o => o.CreatedAt)
            .ThenByDescending(o => o.Id)
            .Select(o => new CrmCustomerOpportunityDto
            {
                Id = o.Id,
                Code = o.Code,
                Name = o.Name,
                OpportunityType = o.OpportunityType.ToString(),
                Stage = o.Stage.ToString(),
                ExpectedValue = o.ExpectedValue,
                Probability = o.Probability,
                ExpectedCloseDate = o.ExpectedCloseDate,
                ClosedAt = o.ClosedAt,
                ProjectId = o.ProjectId,
                SaasSubscriptionId = o.SaasSubscriptionId,
                NeedDescription = o.NeedDescription ?? (o.Lead != null && o.Lead.NeedDescription != "" ? o.Lead.NeedDescription : null)
            })
            .ToListAsync(cancellationToken);

        foreach (var opty in opportunities)
        {
            opty.NeedDescription = CrmLeadNeedTypeExtensions.Normalize(opty.NeedDescription);
            opty.NeedDescriptionLabel = CrmLeadNeedTypeExtensions.GetDisplayLabel(opty.NeedDescription);
            if (Enum.TryParse<CrmPipelineStage>(opty.Stage, out var parsed))
            {
                var normalizedStage = parsed.Normalize();
                opty.Stage = normalizedStage.ToString();
                opty.StageLabel = normalizedStage.GetDisplayLabel();
            }
        }
        customer.Opportunities = opportunities;

        customer.Leads = await dbContext.CrmLeads
            .AsNoTracking()
            .Where(l => l.PartnerId == customerId)
            .OrderByDescending(l => l.CreatedAt)
            .Select(l => new CrmCustomerLeadDto
            {
                Id = l.Id,
                Code = l.Code,
                Name = l.Name,
                CompanyName = l.CompanyName,
                Source = l.Source.ToString(),
                NeedDescription = l.NeedDescription,
                Priority = l.Priority.ToString(),
                Status = l.Status.ToString(),
                ConvertedAt = l.ConvertedAt ?? l.Opportunities
                    .Where(o => o.DeletedAt == null)
                    .OrderBy(o => o.CreatedAt)
                    .Select(o => o.CreatedAt)
                    .FirstOrDefault(),
                ConvertedOpportunityStage = l.Opportunities
                    .Where(o => o.DeletedAt == null)
                    .OrderBy(o => o.Stage == CrmPipelineStage.CLOSED_WON ? 0
                        : o.Stage == CrmPipelineStage.CLOSED_LOST ? 2 : 1)
                    .ThenByDescending(o => o.CreatedAt)
                    .Select(o => o.Stage.ToString())
                    .FirstOrDefault(),
                CreatedAt = l.CreatedAt
            })
            .ToListAsync(cancellationToken);

        var projectRevenue = projectLinks
            .Where(p => p.Status != nameof(ProjectStatus.CANCELLED))
            .GroupBy(p => p.ProjectId)
            .Aggregate((decimal?)0, (total, g) => total + g.First().ContractRevenue);

        var nonProjectWon = opportunities
            .Where(o => o.Stage == nameof(CrmPipelineStage.CLOSED_WON) && !o.ProjectId.HasValue)
            .Sum(o => o.ExpectedValue);

        var openPipeline = opportunities
            .Where(o => Enum.TryParse<CrmPipelineStage>(o.Stage, out var s) && s.IsOpen())
            .Sum(o => o.ExpectedValue);

        customer.RevenueSummary = new CrmCustomerRevenueSummaryDto
        {
            ProjectContractRevenue = projectRevenue,
            NonProjectWonValue = nonProjectWon,
            TotalRevenue = projectRevenue + nonProjectWon,
            OpenPipelineValue = openPipeline
        };

        return customer;
    }
}
