using Application.Common.Helpers;
using System.Text.Json;
using Domain.Entities.Business;
using Domain.Enums;
using Mapster;

namespace Application.Handlers.Projects.DTOs;

public class ProjectResponse
{
    public long ProjectRevision { get; set; }
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ulong? ManagerUserId { get; set; }
    public string? ManagerName { get; set; }
    public ulong? CustomerPartnerId { get; set; }
    public ProjectCustomerResponse? Customer { get; set; }
    public ProjectContractSummaryResponse? Contract { get; set; }
    public string ArchitectureType { get; set; } = string.Empty;
    public string TechnologyStack { get; set; } = string.Empty;
    public int Headcount { get; set; }
    public decimal EstimatedManMonths { get; set; }
    public string Status { get; set; } = string.Empty;
    public string ScheduleStatus { get; set; } = string.Empty;
    public decimal ProgressPercent { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? PlannedEndDate { get; set; }
    public DateOnly? PlannedAcceptanceDate { get; set; }
    public DateOnly? ActualEndDate { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public List<ProjectIndustryResponse> Industries { get; set; } = [];
    public ProjectFinanceSummaryResponse? LatestFinance { get; set; }

    private class Mapping : IRegister
    {
        public void Register(TypeAdapterConfig config)
        {
            config.NewConfig<Project, ProjectResponse>()
                .Map(dest => dest.ProjectRevision, src => src.Revision)
                .Map(dest => dest.UpdatedAt, src => src.LastModifiedAt)
                .Map(dest => dest.Customer, src => src.CustomerPartner != null && src.CustomerPartner.IsCustomer
                    ? new ProjectCustomerResponse(src.CustomerPartner.Id, src.CustomerPartner.Code, src.CustomerPartner.Name)
                    : null)
                .Map(dest => dest.Contract, src => src.Contract == null ? null :
                    new ProjectContractSummaryResponse(src.Contract.ContractNumber, src.Contract.Name,
                        ProjectContractFunctions.CurrentValue(src.Id)!.Value, ProjectContractFunctions.CurrentTax(src.Id), src.Contract.Currency, src.Contract.Status) { BaselineContractValue = src.Contract.ContractValue })
                .Map(dest => dest.ManagerName, src => src.ManagerUser == null ? null :
                    ((src.ManagerUser.LastName ?? "") + " " + (src.ManagerUser.FirstName ?? "")).Trim() != ""
                        ? ((src.ManagerUser.LastName ?? "") + " " + (src.ManagerUser.FirstName ?? "")).Trim()
                        : src.ManagerUser.UserName ?? src.ManagerUser.Email ?? "")
                .Map(dest => dest.Industries, src => src.ProjectIndustries
                    .OrderBy(link => link.IndustryId)
                    .Select(link => new ProjectIndustryResponse(link.IndustryId, link.Industry.Code, link.Industry.Name))
                    .ToList())
                .Map(dest => dest.LatestFinance, src => src.Finances
                    .Where(finance => finance.Id == src.Finances
                        .OrderByDescending(snapshot => snapshot.RecordedAt).ThenByDescending(snapshot => snapshot.Id)
                        .Select(snapshot => (ulong?)snapshot.Id).FirstOrDefault())
                    .Select(finance => new ProjectFinanceSummaryResponse(finance.ContractRevenue, finance.BudgetCost,
                        finance.ActualCostCumulative, finance.EstimatedRemainingCost, finance.ForecastPnL,
                        finance.Currency, finance.RecordedAt, finance.SnapshotSource, finance.AcceptedAmountCumulative,
                        finance.RecognizedRevenueCumulative, finance.ReceivedAmountCumulative, finance.PaidCostCumulative)
                        { UpdateOrigin = finance.UpdateOrigin, ChangeSetId = finance.ChangeSetId, ProjectRevision = finance.ProjectRevision,
                            SourceAcceptanceId = finance.SourceAcceptanceId, SourceAddendumId = finance.SourceAddendumId, TermsAsOfDate = finance.TermsAsOfDate })
                    .FirstOrDefault());

            config.NewConfig<Project, ProjectListItemResponse>()
                .Inherits<Project, ProjectResponse>()
                .Ignore(dest => dest.DurationMonths);

            config.NewConfig<Project, ProjectDetailResponse>()
                .Inherits<Project, ProjectResponse>()
                .Map(dest => dest.PhaseCount, src => src.Phases.Count)
                .Map(dest => dest.AcceptedPhaseCount, src => src.Phases.Count(p => p.Status == ProjectPhaseStatus.ACCEPTED))
                .Map(dest => dest.InProgressPhaseCount, src => src.Phases.Count(p => p.Status == ProjectPhaseStatus.IN_PROGRESS))
                .Map(dest => dest.Configuration, src => src.Configuration == null ? null :
                    new ProjectConfigurationResponse(src.Configuration.ProgressMethod, src.Configuration.DelayWarningDays,
                        src.Configuration.NotificationEnabled, src.Configuration.ExtraSettings))
                .Map(dest => dest.Products, src => src.ProjectProducts
                    .OrderBy(link => link.ProductId).ThenBy(link => link.RelationType)
                    .Select(link => new ProjectProductResponse(
                        link.ProductId, link.Product.Code, link.Product.Name, link.RelationType))
                    .ToList())
                .Map(dest => dest.Partners, src => src.ProjectPartners
                    .OrderBy(link => link.PartnerId).ThenBy(link => link.RelationType)
                    .Select(link => new ProjectPartnerResponse(
                        link.PartnerId, link.Partner.Code, link.Partner.Name, link.RelationType, link.Notes))
                    .ToList());
        }
    }
}

public class ProjectListItemResponse : ProjectResponse
{
    /// <summary>
    /// Elapsed calendar months, rounded to two decimal places. A closed project without an actual end date has an unknown duration.
    /// </summary>
    public decimal? DurationMonths { get; set; }
}

public class ProjectDetailResponse : ProjectResponse
{
    public int PhaseCount { get; set; }
    public int AcceptedPhaseCount { get; set; }
    public int InProgressPhaseCount { get; set; }
    public string Objective { get; set; } = string.Empty;
    public string BusinessValue { get; set; } = string.Empty;
    public ProjectConfigurationResponse? Configuration { get; set; }
    public List<ProjectProductResponse> Products { get; set; } = [];
    public List<ProjectPartnerResponse> Partners { get; set; } = [];
}

public record ProjectIndustryResponse(ulong Id, string Code, string Name);
public record ProjectCustomerResponse(ulong Id, string Code, string Name);

public record ProjectConfigurationResponse(
    string ProgressMethod, int DelayWarningDays, bool NotificationEnabled, JsonElement? ExtraSettings);
