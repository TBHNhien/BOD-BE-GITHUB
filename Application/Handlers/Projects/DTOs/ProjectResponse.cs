using System.Text.Json;
using Domain.Entities.Business;
using Mapster;

namespace Application.Handlers.Projects.DTOs;

public class ProjectListItemResponse
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ulong? ManagerUserId { get; set; }
    public string? ManagerName { get; set; }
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

    private class Mapping : IRegister
    {
        public void Register(TypeAdapterConfig config)
        {
            config.NewConfig<Project, ProjectListItemResponse>()
                .Map(dest => dest.UpdatedAt, src => src.LastModifiedAt)
                .Map(dest => dest.ManagerName, src => src.ManagerUser == null ? null :
                    ((src.ManagerUser.LastName ?? "") + " " + (src.ManagerUser.FirstName ?? "")).Trim() != ""
                        ? ((src.ManagerUser.LastName ?? "") + " " + (src.ManagerUser.FirstName ?? "")).Trim()
                        : src.ManagerUser.UserName ?? src.ManagerUser.Email ?? "")
                .Map(dest => dest.Industries, src => src.ProjectIndustries
                    .OrderBy(link => link.IndustryId)
                    .Select(link => new ProjectIndustryResponse(link.IndustryId, link.Industry.Code, link.Industry.Name))
                    .ToList());

            config.NewConfig<Project, ProjectDetailResponse>()
                .Inherits<Project, ProjectListItemResponse>()
                .Map(dest => dest.Configuration, src => src.Configuration == null ? null :
                    new ProjectConfigurationResponse(src.Configuration.ProgressMethod, src.Configuration.DelayWarningDays,
                        src.Configuration.NotificationEnabled, src.Configuration.ExtraSettings));
        }
    }
}

public class ProjectDetailResponse : ProjectListItemResponse
{
    public string Objective { get; set; } = string.Empty;
    public string BusinessValue { get; set; } = string.Empty;
    public ProjectConfigurationResponse? Configuration { get; set; }
}

public record ProjectIndustryResponse(ulong Id, string Code, string Name);

public record ProjectConfigurationResponse(
    string ProgressMethod, int DelayWarningDays, bool NotificationEnabled, JsonElement? ExtraSettings);
