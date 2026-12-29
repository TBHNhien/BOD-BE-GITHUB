using Application.Common.Constants;
using Application.Common.Localization;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Exceptions;
namespace Application.Handlers.Projects.Services;

public enum ProjectDossierQueryKind { OVERVIEW, TERMS }
public class ProjectDossierReader(
    IProjectDossierRepository repository,
    IProjectRepository projects,
    IDateTimeService clock,
    ProjectSuggestedCostService suggestedCosts)
{
    private DateOnly Today => DateOnly.FromDateTime(clock.SeaNow);
    private DateOnly Date(DateOnly? asOf, int? year = null)
    {
        var date = asOf ?? (year.HasValue ? new DateOnly(year.Value, 12, 31) : Today);
        return date > Today ? Today : date;
    }
    private async Task<Project> Load(ulong id, CancellationToken ct) => await repository.LoadAsync(id, false, ct)
        ?? throw new ProjectDossierException(404, MessageConstants.Project.NotFound);
    public async Task<object> DocumentsAsync(ulong projectId, ulong? documentId, CancellationToken ct)
    {
        var p = await Load(projectId, ct);
        var items = p.Documents.OrderByDescending(d => d.DocumentDate).ThenByDescending(d => d.Id).Select(Document).ToList();
        if (documentId.HasValue) return items.SingleOrDefault(x => x.Id == documentId) ?? throw new ProjectDossierException(404, MessageConstants.ProjectDossier.DocumentNotFound);
        return new { projectId, projectRevision = p.Revision, items };
    }
    public static ProjectDocumentResponse Document(ProjectDocument d) => new(d.Id, d.ProjectId, d.Type, d.DisplayName,
        d.DocumentStatus, d.DocumentDate, d.Notes, d.PhaseId, ProjectDossierMapper.File(d.ProjectId, d.File), d.AllowAiRead);
    public async Task<object> FinancialDetailsAsync(ulong projectId, DateOnly? asOf, CancellationToken ct)
    {
        var p = await Load(projectId, ct); var date = Date(asOf);
        var suggestedCost = await suggestedCosts.GetForProjectAsync(p, date, ct);
        return new { projectId, projectRevision = p.Revision, asOfDate = date, costBreakdown = Cost(p, date, suggestedCost), accountsReceivable = AR(p, date) };
    }
    public static ProjectARResponse AR(Project p, DateOnly date)
    {
        var phases = p.Phases.Where(ph => !ph.IsGeneralFinance).ToList();
        var values = phases.Select(ph => ProjectFinancials.PhaseReceivable(ph, date)).ToList();
        return new(ProjectFinancials.SumComplete(values), p.Currency, null, null)
        {
            Source = "PHASE_ROLLUP", KnownPhaseCount = values.Count(v => v.HasValue), ExpectedPhaseCount = phases.Count
        };
    }
    public static decimal? CalculateResourcePersonnelCost(Project p)
    {
        if (p.Resources.Count > 0)
        {
            var totals = p.Resources
                .Select(r =>
                {
                    decimal? effectiveCost = r.UnitCostOverride ?? r.ResourceRole?.DefaultUnitCost;
                    return effectiveCost.HasValue ? r.Quantity * effectiveCost.Value : (decimal?)null;
                })
                .Where(v => v.HasValue)
                .Select(v => v!.Value)
                .ToList();

            return totals.Count > 0 ? totals.Sum() : null;
        }

        var legacyRoles = new (int? Count, decimal? UnitCost)[]
        {
            (p.ResourceDev, p.ResourceDevCost),
            (p.ResourceBa, p.ResourceBaCost),
            (p.ResourceQa, p.ResourceQaCost),
            (p.ResourceImplementation, p.ResourceImplementationCost),
            (p.ResourceSupportOps, p.ResourceSupportOpsCost),
            (p.ResourcePmo, p.ResourcePmoCost)
        };

        var legacyTotals = legacyRoles
            .Where(r => r.Count.HasValue && r.UnitCost.HasValue)
            .Select(r => r.Count!.Value * r.UnitCost!.Value)
            .ToList();

        return legacyTotals.Count > 0 ? legacyTotals.Sum() : null;
    }

    public static object Resources(Project p)
    {
        if (p.Resources.Count > 0)
        {
            var ordered = p.Resources
                .OrderBy(r => r.ResourceRole?.SortOrder ?? int.MaxValue)
                .ThenBy(r => r.ResourceRole?.Name ?? string.Empty)
                .ThenBy(r => r.ResourceRoleId)
                .ToList();

            var total = ordered.Sum(x => x.Quantity);
            var items = ordered.Select(r =>
            {
                decimal? defaultUnitCost = r.ResourceRole?.DefaultUnitCost;
                decimal? unitCost = r.UnitCostOverride ?? defaultUnitCost;
                decimal? roleTotalCost = unitCost.HasValue ? r.Quantity * unitCost.Value : null;
                return new
                {
                    resourceRoleId = r.ResourceRoleId,
                    role = r.ResourceRole?.Code ?? string.Empty,
                    roleName = r.ResourceRole?.Name ?? string.Empty,
                    count = r.Quantity,
                    quantity = r.Quantity,
                    percentage = total > 0 ? r.Quantity / (decimal?)total * 100 : null,
                    defaultUnitCost,
                    unitCostOverride = r.UnitCostOverride,
                    unitCost,
                    isCustomCost = r.UnitCostOverride.HasValue,
                    totalCost = roleTotalCost,
                    notes = r.Notes
                };
            }).ToList();

            var knownCosts = items.Where(x => x.totalCost.HasValue).Select(x => x.totalCost!.Value).ToList();
            decimal? totalEstimatedCost = knownCosts.Count > 0 ? knownCosts.Sum() : null;

            return new
            {
                total = (int?)total,
                knownTotal = (long)total,
                isComplete = true,
                currency = p.Currency,
                totalEstimatedCost,
                items
            };
        }

        var legacyRoles = new (string Role, string Name, int? Count, decimal? UnitCost)[]
        {
            ("DEV", "DEV", p.ResourceDev, p.ResourceDevCost),
            ("BA", "BA", p.ResourceBa, p.ResourceBaCost),
            ("QA", "QA", p.ResourceQa, p.ResourceQaCost),
            ("IMPLEMENTATION", L.Get("Project_LegacyRole_Implementation"), p.ResourceImplementation, p.ResourceImplementationCost),
            ("SUPPORT_OPS", L.Get("Project_LegacyRole_SupportOps"), p.ResourceSupportOps, p.ResourceSupportOpsCost),
            ("PMO", "PMO", p.ResourcePmo, p.ResourcePmoCost)
        };
        var hasLegacy = legacyRoles.Any(r => r.Count.HasValue || r.UnitCost.HasValue);
        if (!hasLegacy)
        {
            return new
            {
                total = (int?)null,
                knownTotal = 0L,
                isComplete = false,
                currency = p.Currency,
                totalEstimatedCost = (decimal?)null,
                items = Array.Empty<object>()
            };
        }

        int? legacyTotal = legacyRoles.All(x => x.Count.HasValue) ? legacyRoles.Sum(x => x.Count!.Value) : null;
        var legacyItems = legacyRoles.Select(r =>
        {
            decimal? roleTotalCost = r.Count.HasValue && r.UnitCost.HasValue
                ? r.Count.Value * r.UnitCost.Value
                : null;
            return new
            {
                resourceRoleId = (ulong?)null,
                role = r.Role,
                roleName = r.Name,
                count = r.Count,
                quantity = r.Count,
                percentage = legacyTotal > 0 ? r.Count / (decimal?)legacyTotal * 100 : null,
                defaultUnitCost = (decimal?)null,
                unitCostOverride = r.UnitCost,
                unitCost = r.UnitCost,
                isCustomCost = r.UnitCost.HasValue,
                totalCost = roleTotalCost,
                notes = (string?)null
            };
        }).ToList();

        var legacyKnownCosts = legacyItems.Where(x => x.totalCost.HasValue).Select(x => x.totalCost!.Value).ToList();
        decimal? legacyEstimatedCost = legacyKnownCosts.Count > 0 ? legacyKnownCosts.Sum() : null;

        return new
        {
            total = legacyTotal,
            knownTotal = legacyRoles.Where(x => x.Count.HasValue).Sum(x => (long)x.Count!.Value),
            isComplete = legacyTotal.HasValue,
            currency = p.Currency,
            totalEstimatedCost = legacyEstimatedCost,
            items = legacyItems
        };
    }
    public static object Cost(Project p, DateOnly date, ProjectSuggestedCost? suggestedCost = null)
    {
        var cost = ProjectFinancials.LatestCost(p, date);
        var entries = new List<(string Category, decimal? ConfiguredAmount, decimal? SuggestedAmount)>
        {
            ("PERSONNEL", cost?.Personnel, null),
            ("INFRA_CLOUD", cost?.InfraCloud, suggestedCost?.InfraCloudSuggested),
            ("EQUIPMENT_IOT", cost?.EquipmentIot, null),
            ("OUTSOURCE", cost?.Outsource, null),
            ("OPERATIONS", cost?.Operations, suggestedCost?.OperationsSuggested),
            ("OTHER", cost?.Other, null)
        };
        // Entered on the project itself; a project without commission is not an incomplete breakdown.
        if (ProjectFinancials.Commission(p, date) is { } commission)
            entries.Add(("COMMISSION", commission, null));
        var resolved = entries.Select(x => (
            x.Category,
            x.ConfiguredAmount,
            x.SuggestedAmount,
            Amount: x.ConfiguredAmount ?? x.SuggestedAmount,
            IsSuggested: !x.ConfiguredAmount.HasValue && x.SuggestedAmount.HasValue
        )).ToList();
        var total = cost == null ? null : ProjectFinancials.SumComplete(resolved.Select(x => x.Amount));
        var phaseCost = ProjectFinancials.Project(p, date, suggestedCost).ActualCostCumulative;
        var aligned = cost != null && phaseCost.HasValue;
        var matches = total.HasValue && phaseCost.HasValue && total == phaseCost && aligned;
        return new
        {
            currency = p.Currency,
            reportDate = cost?.ReportDate,
            recordedAt = cost?.RecordedAt,
            source = "PROJECT_COST_BREAKDOWN",
            suggestedPeriodStart = suggestedCost?.PeriodFrom,
            suggestedPeriodEnd = suggestedCost?.PeriodTo,
            suggestedActiveMonthCount = suggestedCost?.ActiveMonthCount,
            activeProjectCount = suggestedCost?.LatestActiveProjectCount,
            suggestedMonthlyBreakdown = suggestedCost?.MonthlyBreakdown.Select(m => new
            {
                periodStart = m.PeriodStart,
                activeProjectCount = m.ActiveProjectCount,
                projectActiveDays = m.ProjectActiveDays,
                totalActiveDays = m.TotalActiveDays,
                infraCloudCompanyExpense = m.InfraCloudCompanyExpense,
                operationsCompanyExpense = m.OperationsCompanyExpense,
                infraCloudSuggested = m.InfraCloudSuggested,
                operationsSuggested = m.OperationsSuggested
            }),
            projectTotalCost = phaseCost,
            phaseTotalCost = (decimal?)null,
            totalBreakdown = total,
            knownSubtotal = resolved.Where(x => x.Amount.HasValue).Sum(x => x.Amount!.Value),
            difference = total - phaseCost,
            isComplete = total.HasValue,
            isAligned = aligned,
            isReconciled = matches,
            canRenderDonut = matches && total > 0,
            items = resolved.Select(x => new
            {
                category = x.Category,
                amount = x.Amount,
                configuredAmount = x.ConfiguredAmount,
                suggestedAmount = x.SuggestedAmount,
                isSuggested = x.IsSuggested,
                percentage = matches && total > 0 ? x.Amount / total * 100 : null
            })
        };
    }
    public async Task<object> ReadAsync(ProjectDossierQueryKind kind, ulong projectId, DateOnly? asOfDate, CancellationToken ct, int? year = null)
    {
        var p = kind == ProjectDossierQueryKind.OVERVIEW
            ? await repository.LoadOverviewAsync(projectId, ct) ?? throw new ProjectDossierException(404, MessageConstants.Project.NotFound)
            : await Load(projectId, ct);
        var date = Date(asOfDate, year); var reportYear = year ?? date.Year;
        var terms = p.Contract == null ? null : ProjectContractTerms.Resolve(p.Contract, date);
        if (kind == ProjectDossierQueryKind.TERMS) return new
        {
            projectId,
            projectRevision = p.Revision,
            terms,
            history = p.Contract?.ValueReports.OrderByDescending(v => v.ReportDate).ThenByDescending(v => v.RecordedAt).Select(v => new
            {
                v.Id,
                v.ReportDate,
                v.RecordedAt,
                v.ContractValue,
                v.TaxAmount,
                v.ChangedFields,
                v.Currency,
                v.CreatedByUserId,
                v.Reason
            })
        };
        var suggestedContext = await suggestedCosts.LoadContextAsync(date, ct);
        var suggestedCost = suggestedContext.ResolveForProject(p, date);
        var finance = ProjectFinancials.Project(p, date, suggestedCost);
        var customerProjects = p.CustomerPartnerId.HasValue ? await repository.LoadCustomerProjectsAsync(p.CustomerPartnerId.Value, ct) : [];
        var customerRows = customerProjects.Where(x => ProjectReportingScope.Contains(x, new DateOnly(reportYear, 1, 1), date))
            .Select(x =>
            {
                var projectFinance = ProjectFinancials.Project(x, date, suggestedContext.ResolveForProject(x, date));
                return new
                {
                    x.Id,
                    x.Code,
                    x.Name,
                    x.Currency,
                    contractValue = x.Contract == null ? null : ProjectContractTerms.Resolve(x.Contract, date).ContractValue,
                    revenue = projectFinance.RecognizedRevenueCumulative,
                    receivedAmount = projectFinance.ReceivedAmountCumulative,
                    cost = projectFinance.ActualCostCumulative,
                    profit = projectFinance.RecognizedRevenueCumulative - projectFinance.ActualCostCumulative,
                    ar = AR(x, date).Amount
                };
            }).ToList();
        var warnings = new List<string>();
        if (p.Phases.Any(ph => !ph.UsesReceiptFinance)) warnings.Add("LEGACY_PHASE_FINANCE_REQUIRES_REVIEW");
        warnings.Add("MONTHLY_COST_AND_PAID_AMOUNT_UNAVAILABLE");
        if (p.Contract == null) warnings.Add("CONTRACT_MISSING");
        if (p.CustomerPartnerId == null) warnings.Add("CUSTOMER_MISSING");
        if (!finance.RecognizedRevenueCumulative.HasValue || !finance.ActualCostCumulative.HasValue) warnings.Add("FINANCE_INCOMPLETE");
        var allocated = ProjectFinancials.SumComplete(p.Phases.Where(x => !x.IsGeneralFinance).Select(x => x.AllocatedValue));
        if (allocated != terms?.ContractValue || allocated == null) warnings.Add("PHASE_VALUES_DIFFER_FROM_CONTRACT");
        if (p.Phases.Any(x => x.IsGeneralFinance)) warnings.Add("GENERAL_FINANCE_UNALLOCATED_ONLY");
        var monthly = Enumerable.Range(1, 12).Select(month =>
        {
            var end = new DateOnly(reportYear, month, System.DateTime.DaysInMonth(reportYear, month));
            var cutoff = end > date ? date : end;
            var future = new DateOnly(reportYear, month, 1) > date;
            var monthSuggested = future ? null : suggestedContext.ResolveForProject(p, cutoff);
            var snapshot = future ? null : cutoff == date ? finance : ProjectFinancials.Project(p, cutoff, monthSuggested);
            var revenue = snapshot?.RecognizedRevenueCumulative;
            var cost = snapshot?.ActualCostCumulative;
            var profit = revenue - cost;
            var progress = p.ProgressHistories.Where(h => h.ReportDate <= cutoff).OrderByDescending(h => h.ReportDate)
                .ThenByDescending(h => h.RecordedAt).ThenByDescending(h => h.Id).FirstOrDefault();
            return new
            {
                year = reportYear,
                month,
                asOfDate = future ? (DateOnly?)null : cutoff,
                isCumulative = true,
                revenue,
                cost,
                profit,
                cumulativeRevenue = revenue,
                cumulativeCost = cost,
                cumulativeProfit = profit,
                receivedAmount = snapshot?.ReceivedAmountCumulative,
                paidAmount = snapshot?.PaidCostCumulative,
                cashAllocationBasis = "ACCEPTED_DATE_WITH_LEGACY_MONTHS",
                finance = snapshot == null ? null : ProjectFinanceResponse.From(snapshot),
                progressPercent = future ? null : progress?.ProgressPercent,
                plannedProgressPercent = future ? null : progress?.PlannedProgressPercent,
                progressReportDate = future ? null : progress?.ReportDate
            };
        }).ToList();
        var phases = p.Phases.Where(x => !x.IsGeneralFinance).OrderBy(x => x.Sequence).Select(phase =>
        {
            var f = ProjectFinancials.Phase(phase, date);
            var phaseResponse = ProjectPhaseResponse.From(phase, f == null ? null : ProjectPhaseFinanceResponse.From(f), date, p.ReceiptsIncludeVat);
            var total = phaseResponse.CollectibleAmount;
            var receipt = phaseResponse.ReceivedAmount;
            var remaining = total.HasValue && receipt.HasValue ? Math.Max(total.Value - receipt.Value, 0) : (decimal?)null;
            return new
            {
                phase = phaseResponse,
                collectibleAmount = total,
                receivedAmountCumulative = receipt,
                remainingAmount = remaining,
                paymentStatus = phaseResponse.PaymentStatus,
                contractSharePercent = terms?.ContractValue > 0 ? phase.AllocatedValue / terms.ContractValue * 100 : null
            };
        }).ToList();
        var customer = p.CustomerPartner;
        var industryLinks = p.ProjectIndustries.Where(link => link.Industry is { DeletedAt: null }).Take(2).ToArray();
        var industry = industryLinks is [var link]
            ? new ProjectIndustryResponse(link.IndustryId, link.Industry.Code, link.Industry.Name)
            : null;
        var projectProgress = p.ProgressHistories.Where(h => h.ReportDate <= date).OrderByDescending(h => h.ReportDate).ThenByDescending(h => h.RecordedAt).ThenByDescending(h => h.Id).FirstOrDefault();
        var latestPhase = p.Phases.Where(phase => !phase.IsGeneralFinance)
            .OrderByDescending(phase => phase.CreatedAt).ThenByDescending(phase => phase.Id).FirstOrDefault();
        var timeline = latestPhase is null ? null : ProjectMilestonesResponse.From(latestPhase, p.Revision);
        return new
        {
            projectId,
            projectRevision = p.Revision,
            asOfDate = date,
            metadataScope = "CURRENT",
            milestonePhaseId = timeline?.PhaseId,
            currentMilestone = timeline?.CurrentMilestone,
            milestones = timeline?.Milestones ?? [],
            project = new
            {
                p.Id,
                p.Code,
                p.Name,
                p.Description,
                p.Objective,
                p.BusinessValue,
                p.ArchitectureType,
                p.TechnologyStack,
                p.Status,
                p.ScheduleStatus,
                progressPercent = projectProgress?.ProgressPercent,
                plannedProgressPercent = projectProgress?.PlannedProgressPercent,
                progressReportDate = projectProgress?.ReportDate,
                p.StartDate,
                p.PlannedEndDate,
                p.ActualStartDate,
                p.ActualEndDate,
                p.CustomerPartnerId,
                contacts = p.ProjectContacts
                    .Where(x => x.PartnerContact != null)
                    .OrderBy(x => x.PartnerContact.Name)
                    .ThenBy(x => x.PartnerContactId)
                    .Select(x => new
                    {
                        id = x.PartnerContactId,
                        x.PartnerContact.Name,
                        x.PartnerContact.Title,
                        x.PartnerContact.Phone,
                        x.PartnerContact.Email
                    })
                    .ToList(),
                industry,
                p.LogoFileId,
                customerLogoFileId = customer?.LogoFileId
            },
            contract = terms,
            salesAccounts = p.SalesAccounts.Select(s => new { s.UserId, name = s.User?.FullName }),
            resourceBreakdown = Resources(p),
            saasSubscriptions = await projects.GetProjectSaasSubscriptionsAsync(p.Id, null, ct),
            products = p.ProjectProducts.Where(x => x.RelationType == "IMPLEMENTATION").Select(x => new
            {
                x.ProductId,
                x.Product.Code,
                x.Product.Name,
                x.Product.Description,
                x.RelationType
            }),
            customer = customer == null ? null : new
            {
                customer.Id,
                customer.Code,
                customer.Name,
                customer.LogoFileId,
                customer.PartnerType,
                customer.IsDigitalTransformation,
                customer.ProvinceId,
                provinceName = customer.Province?.Name,
                customer.RepresentativeName,
                customer.Email,
                customer.Phone,
                customer.Address,
                customer.TaxCode,
                customer.OnboardedDate,
                customer.IndustryId,
                customer.OwnerUserId
            },
            customerPortfolio = new
            {
                projectCount = customerRows.Count,
                items = customerRows,
                byCurrency = customerRows.GroupBy(x => x.Currency).Select(g =>
                {
                    var receivedAmount = ProjectFinancials.SumComplete(g.Select(x => x.receivedAmount));
                    var revenue = ProjectFinancials.SumComplete(g.Select(x => x.revenue));
                    var cost = ProjectFinancials.SumComplete(g.Select(x => x.cost));
                    return new
                    {
                        currency = g.Key,
                        projectCount = g.Count(),
                        contractValue = ProjectFinancials.SumComplete(g.Select(x => x.contractValue)),
                        revenue,
                        receivedAmount,
                        cost,
                        profit = revenue - cost,
                        knownReceivedAmountCount = g.Count(x => x.receivedAmount.HasValue),
                        knownCostCount = g.Count(x => x.cost.HasValue),
                        knownProfitCount = g.Count(x => x.profit.HasValue),
                        accountsReceivable = ProjectFinancials.SumComplete(g.Select(x => x.ar)),
                        knownARCount = g.Count(x => x.ar.HasValue)
                    };
                })
            },
            finance = ProjectFinanceResponse.From(finance),
            monthlyFinance = monthly,
            unassignedPhaseCount = p.Phases.Count(ph => !ph.ActualAcceptanceDate.HasValue),
            receiptAmountBasis = "NET_EXCLUDING_TAX",
            costSource = "PROJECT_COST_BREAKDOWN",
            hasMonthlyCostSource = false,
            monthlyAllocationBasis = "ACTUAL_ACCEPTANCE_DATE",
            monthlyCashAllocationBasis = "ACCEPTED_DATE_WITH_LEGACY_MONTHS",
            unassignedLegacyCashPhaseCount = p.Phases.Count(ph => !ph.UsesReceiptFinance && !ProjectPhaseMonthlyCash.HasSource(ph) &&
                ProjectFinancials.Phase(ph, date) is { } legacy && (legacy.ReceivedAmountCumulative.HasValue || legacy.PaidCostCumulative.HasValue)),
            costBreakdown = Cost(p, date, suggestedCost),
            accountsReceivable = AR(p, date),
            cashCollection = ProjectFinancials.Collection(terms?.ContractValue, finance.ReceivedAmountCumulative, p.Currency, false),
            documents = p.Documents.Select(Document),
            phases,
            warnings
        };
    }
}
