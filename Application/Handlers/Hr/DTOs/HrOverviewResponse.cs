using Application.Handlers.Dashboard.DTOs;

namespace Application.Handlers.Hr.DTOs;

public class ExecutiveHrOverviewResponse
{
    public DashboardPeriodInfoDto PeriodInfo { get; set; } = new();
    public HrSummaryDto Summary { get; set; } = new();
    public List<HrDepartmentHeadcountDto> Departments { get; set; } = [];
    public List<HrOrgChartNodeDto> OrgChart { get; set; } = [];
    public HrComparisonDto Comparison { get; set; } = new();
    public List<HrMonthlyPointDto> Monthly { get; set; } = [];
    public List<HrTenureBucketDto> Tenures { get; set; } = [];
    public HrWorkforceDto Workforce { get; set; } = new();
}

/// <summary>
/// Ready-to-render workforce figures: the monthly entries (HR_METRICS) when the period has any, otherwise HRM.
/// Null means not entered, or no comparable previous value.
/// </summary>
public class HrWorkforceDto
{
    /// <summary>True when the figures come from the monthly entries instead of HRM.</summary>
    public bool IsEntered { get; set; }
    /// <summary>Headcount at period end from HR_METRICS headcount (= existingHeadcount) or HRM.</summary>
    public decimal? Headcount { get; set; }
    /// <summary>
    /// Everyone employed at period end = <see cref="Headcount"/>. Only when no headcount was ever entered:
    /// <see cref="EmployeeCount"/> + <see cref="NonEmployeeCount"/>.
    /// </summary>
    public decimal? ExistingHeadcount { get; set; }
    /// <summary>Official employees from officialHeadcount (or HRM headcount on fallback).</summary>
    public decimal? EmployeeCount { get; set; }
    /// <summary>Non-official staff = <see cref="Headcount"/> - <see cref="EmployeeCount"/> (0 on HRM fallback).</summary>
    public decimal? NonEmployeeCount { get; set; }
    /// <summary>Existing headcount not split yet because officialHeadcount was not entered; 0 once it is.</summary>
    public decimal? UnclassifiedCount { get; set; }
    public decimal? NewHires { get; set; }
    public decimal? Resignations { get; set; }
    /// <summary>Resignations / headcount at period end (%).</summary>
    public decimal? AttritionPercent { get; set; }
    public decimal? PreviousNewHires { get; set; }
    public decimal? PreviousResignations { get; set; }
    public decimal? HeadcountDeltaPercent { get; set; }
    public decimal? NewHiresDeltaPercent { get; set; }
    public decimal? ResignationsDeltaPercent { get; set; }
    public decimal? AttritionDeltaPoints { get; set; }
    public List<HrMonthlyPointDto> Monthly { get; set; } = [];
}

/// <summary>Quân số cuối kỳ này / kỳ trước và tuyển mới, nghỉ việc của kỳ so sánh.</summary>
public class HrComparisonDto
{
    public int HeadcountAtPeriodEnd { get; set; }
    public int HeadcountAtComparePeriodEnd { get; set; }
    public int NewHiresInComparePeriod { get; set; }
    public int ResignationsInComparePeriod { get; set; }
}

/// <summary>Một tháng trong kỳ: quân số cuối tháng, tuyển mới, nghỉ việc, tỷ lệ nghỉ việc (%) theo quân số bình quân.</summary>
public class HrMonthlyPointDto
{
    /// <summary>Ngày đầu tháng.</summary>
    public DateOnly Month { get; set; }
    public int Headcount { get; set; }
    public int EmployeeCount { get; set; }
    public int NonEmployeeCount { get; set; }
    public int NewHires { get; set; }
    public int Resignations { get; set; }
    public decimal AttritionPercent { get; set; }
}

/// <summary>Nhóm thâm niên của nhân sự đang làm tại cuối kỳ: Under3Months, From3To6Months, From6To12Months, Over1Year.</summary>
public class HrTenureBucketDto
{
    public string Code { get; set; } = string.Empty;
    public int EmployeeCount { get; set; }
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
