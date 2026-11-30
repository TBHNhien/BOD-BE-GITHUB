using Application.Handlers.Dashboard.DTOs;

namespace Application.Handlers.Hr.DTOs;

public class ExecutiveHrOverviewResponse
{
    public DashboardPeriodInfoDto PeriodInfo { get; set; } = new();
    public HrSummaryDto Summary { get; set; } = new();
    public List<HrDepartmentHeadcountDto> Departments { get; set; } = [];
    public List<HrOrgChartNodeDto> OrgChart { get; set; } = [];
}

public class HrSummaryDto
{
    public int TotalEmployees { get; set; }
    public int NewHiresInPeriod { get; set; }
    public int ResignationsInPeriod { get; set; }
    public int ActiveCount { get; set; }
    public int OnboardingCount { get; set; }
    public int OffboardingCount { get; set; }
    public int OnLeaveCount { get; set; }
    public int TerminatedCount { get; set; }
    public int InactiveCount { get; set; }
    public DateTime? LastSyncedAt { get; set; }
}

public class HrDepartmentHeadcountDto
{
    public ulong? DepartmentId { get; set; }
    public string? ExternalId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int EmployeeCount { get; set; }
    public int NewHiresInPeriod { get; set; }
    public int ResignationsInPeriod { get; set; }
}

public class HrOrgChartNodeDto
{
    public ulong Id { get; set; }
    public string ExternalId { get; set; } = string.Empty;
    public string EmployeeCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? JobTitle { get; set; }
    public string? DepartmentCode { get; set; }
    public string? DepartmentName { get; set; }
    public string Status { get; set; } = string.Empty;
    public int DirectReportCount { get; set; }
    public int TotalSubordinateCount { get; set; }
    public List<HrOrgChartNodeDto> Children { get; set; } = [];
}
