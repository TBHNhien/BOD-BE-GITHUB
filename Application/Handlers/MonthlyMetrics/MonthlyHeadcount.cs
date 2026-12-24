namespace Application.Handlers.MonthlyMetrics;

/// <summary>
/// Month-end headcount is never typed in: headcount = existingHeadcount + hires. Leavers are already gone and are not counted.
/// A month entered before existingHeadcount existed keeps its typed headcount.
/// </summary>
public static class MonthlyHeadcount
{
    public const string Code = "headcount";
    public const string ExistingCode = "existingHeadcount";
    public const string HiresCode = "hires";
    public const string LeaversCode = "leavers";
    public const string LevelExecutiveCode = "levelExecutive";
    public const string LevelManagerCode = "levelManager";
    public const string LevelStaffCode = "levelStaff";
    public const string LevelContractorCode = "levelContractor";
    public const string LevelInternCode = "levelIntern";

    public static readonly string[] EmployeeLevelCodes =
    [
        LevelExecutiveCode,
        LevelManagerCode,
        LevelStaffCode
    ];

    public static readonly string[] NonEmployeeLevelCodes =
    [
        LevelContractorCode,
        LevelInternCode
    ];

    public static readonly string[] AllLevelCodes =
    [
        LevelExecutiveCode,
        LevelManagerCode,
        LevelStaffCode,
        LevelContractorCode,
        LevelInternCode
    ];

    /// <summary>Overwrites <see cref="Code"/> in the HR_METRICS values when the existing staff figure is entered.</summary>
    public static void Apply(Dictionary<string, decimal> values)
    {
        if (values.TryGetValue(ExistingCode, out var existing))
            values[Code] = existing + values.GetValueOrDefault(HiresCode);
    }
}
