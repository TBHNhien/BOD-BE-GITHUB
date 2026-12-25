using System.Text.Json;
using Application.Handlers.Projects.Services;
using Domain.Entities.Business;
using Domain.Enums;
namespace Application.Handlers.Projects.DTOs;

public class ProjectResponse
{
    public string MetadataScope => "CURRENT";
    public long ProjectRevision { get; set; }
    public ulong Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public ulong? ManagerUserId { get; set; }
    public string? ManagerName { get; set; }
    public ulong? CustomerPartnerId { get; set; }
    public ulong? LogoFileId { get; set; }
    public ulong? CustomerLogoFileId { get; set; }
    public ProjectCustomerResponse? Customer { get; set; }
    public List<ProjectContactResponse> Contacts { get; set; } = [];
    public ProjectContractSummaryResponse? Contract { get; set; }
    public string ArchitectureType { get; set; } = "";
    public string TechnologyStack { get; set; } = "";
    public int? Headcount { get; set; }
    public decimal? EstimatedManMonths { get; set; }
    public string Status { get; set; } = "";
    public string ScheduleStatus { get; set; } = "";
    public decimal? ProgressPercent { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? PlannedEndDate { get; set; }
    public DateOnly? PlannedAcceptanceDate { get; set; }
    public DateOnly? ActualStartDate { get; set; }
    public DateOnly? ActualEndDate { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string Currency { get; set; } = "VND";
    public bool ReceiptsIncludeVat { get; set; }
    public ulong[] SalesUserIds { get; set; } = [];
    public List<ProjectIndustryResponse> Industries { get; set; } = [];
    public ProjectFinanceSummaryResponse? LatestFinance { get; set; }
    internal static T Fill<T>(T dto, Project p, DateOnly date, ProjectSuggestedCost? suggestedCost = null) where T : ProjectResponse
    {
        dto.Id = p.Id; dto.ProjectRevision = p.Revision; dto.Code = p.Code; dto.Name = p.Name; dto.Description = p.Description;
        dto.ManagerUserId = p.ManagerUserId; dto.ManagerName = p.ManagerUser?.FullName; dto.CustomerPartnerId = p.CustomerPartnerId;
        dto.LogoFileId = p.LogoFileId; dto.CustomerLogoFileId = p.CustomerPartner?.LogoFileId;
        dto.Customer = p.CustomerPartner == null ? null : new(
            p.CustomerPartner.Id,
            p.CustomerPartner.Code,
            p.CustomerPartner.Name,
            p.CustomerPartner.IsDigitalTransformation,
            p.CustomerPartner.ProvinceId,
            p.CustomerPartner.Province?.Name,
            p.CustomerPartner.RepresentativeName);
        dto.Contacts = p.ProjectContacts
            .Where(x => x.PartnerContact != null)
            .OrderBy(x => x.PartnerContact.Name)
            .ThenBy(x => x.PartnerContactId)
            .Select(x => new ProjectContactResponse(
                x.PartnerContactId,
                x.PartnerContact.Name,
                x.PartnerContact.Title,
                x.PartnerContact.Phone,
                x.PartnerContact.Email))
            .ToList();
        var terms = p.Contract == null ? null : ProjectContractTerms.Resolve(p.Contract, date);
        dto.Contract = p.Contract == null ? null : new(p.Contract.ContractNumber, p.Contract.Name, terms?.ContractValue, terms?.TaxAmount, p.Currency, p.Contract.Status);
        dto.ArchitectureType = p.ArchitectureType; dto.TechnologyStack = p.TechnologyStack; dto.Headcount = p.Headcount; dto.EstimatedManMonths = p.EstimatedManMonths;
        var progress = p.ProgressHistories.Where(h => h.ReportDate <= date).OrderByDescending(h => h.ReportDate).ThenByDescending(h => h.RecordedAt).ThenByDescending(h => h.Id).FirstOrDefault();
        dto.Status = p.Status; dto.ScheduleStatus = p.ScheduleStatus; dto.ProgressPercent = progress?.ProgressPercent;
        dto.StartDate = p.StartDate; dto.PlannedEndDate = p.PlannedEndDate; dto.PlannedAcceptanceDate = p.PlannedAcceptanceDate;
        dto.ActualStartDate = p.ActualStartDate; dto.ActualEndDate = p.ActualEndDate; dto.CreatedAt = p.CreatedAt; dto.UpdatedAt = p.LastModifiedAt;
        dto.Currency = p.Currency; dto.ReceiptsIncludeVat = p.ReceiptsIncludeVat; dto.SalesUserIds = p.SalesAccounts.Select(x => x.UserId).ToArray();
        dto.Industries = p.ProjectIndustries.Where(x => x.Industry != null).Select(x => new ProjectIndustryResponse(x.IndustryId, x.Industry.Code, x.Industry.Name)).ToList();
        dto.LatestFinance = ProjectFinanceResponse.From(ProjectFinancials.Project(p, date, suggestedCost)); return dto;
    }
}
public class ProjectListItemResponse : ProjectResponse
{
    public decimal? DurationMonths { get; set; }
    public static ProjectListItemResponse From(Project p, DateOnly date, ProjectSuggestedCost? suggestedCost = null) =>
        Fill(new ProjectListItemResponse(), p, date, suggestedCost);
}
public class ProjectDetailResponse : ProjectResponse
{
    public int PhaseCount { get; set; }
    public int AcceptedPhaseCount { get; set; }
    public int InProgressPhaseCount { get; set; }
    public string Objective { get; set; } = "";
    public string BusinessValue { get; set; } = "";
    public decimal? CommissionAmount { get; set; }
    public decimal? CommissionPercent { get; set; }
    public ProjectConfigurationResponse? Configuration { get; set; }
    public List<ProjectProductResponse> Products { get; set; } = [];
    public List<ProjectSaasSubscriptionResponse> SaasSubscriptions { get; set; } = [];
    public List<ProjectPartnerResponse> Partners { get; set; } = [];
    public object? Resources { get; set; }
    public static ProjectDetailResponse From(Project p, DateOnly date, ProjectSuggestedCost? suggestedCost = null)
    {
        var d = Fill(new ProjectDetailResponse(), p, date, suggestedCost); d.Objective = p.Objective; d.BusinessValue = p.BusinessValue;
        d.CommissionAmount = p.CommissionAmount;
        d.CommissionPercent = p.CommissionPercent;
        d.PhaseCount = p.Phases.Count(x => !x.IsGeneralFinance); d.AcceptedPhaseCount = p.Phases.Count(x => !x.IsGeneralFinance && x.Status == ProjectPhaseStatus.ACCEPTED);
        d.InProgressPhaseCount = p.Phases.Count(x => !x.IsGeneralFinance && x.Status is ProjectPhaseStatus.IN_PROGRESS or ProjectPhaseStatus.UAT or ProjectPhaseStatus.PENDING_ACCEPTANCE or ProjectPhaseStatus.PARTIALLY_ACCEPTED);
        d.Products = p.ProjectProducts.Where(x => x.Product != null).Select(x => new ProjectProductResponse(x.ProductId, x.Product.Code, x.Product.Name, x.RelationType)).ToList();
        d.Partners = p.ProjectPartners.Where(x => x.Partner != null).Select(x => new ProjectPartnerResponse(x.PartnerId, x.Partner.Code, x.Partner.Name, x.RelationType, x.Notes)).ToList();
        d.Resources = ProjectDossierReader.Resources(p);
        if (p.Configuration is { } c) d.Configuration = new(c.ProgressMethod, c.DelayWarningDays, c.NotificationEnabled, c.ExtraSettings);
        return d;
    }
}
public record ProjectIndustryResponse(ulong Id, string Code, string Name);
public record ProjectCustomerResponse(
    ulong Id,
    string Code,
    string Name,
    bool IsDigitalTransformation = false,
    ulong? ProvinceId = null,
    string? ProvinceName = null,
    string? RepresentativeName = null);
public record ProjectContactResponse(
    ulong Id,
    string Name,
    string? Title,
    string? Phone,
    string? Email);
public record ProjectConfigurationResponse(string ProgressMethod, int DelayWarningDays, bool NotificationEnabled, JsonElement? ExtraSettings);
