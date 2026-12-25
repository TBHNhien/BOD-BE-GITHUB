namespace Application.Handlers.MonthlyMetrics;

/// <summary>
/// Month-end headcount is the entered existingHeadcount as is: it already includes new hires and excludes leavers,
/// so hires and leavers are only reported and never change it.
/// A month entered before existingHeadcount existed keeps its typed headcount.
/// </summary>
public static class MonthlyHeadcount
{
    public const string Code = "headcount";
    public const string ExistingCode = "existingHeadcount";
    public const string HiresCode = "hires";
    public const string LeaversCode = "leavers";
    /// <summary>Official employees among the existing headcount; the rest are non-official and computed, never typed in.</summary>
    public const string OfficialCode = "officialHeadcount";

    /// <summary>Levels (BĐH, Leader, Member) typed in before <see cref="OfficialCode"/> existed. No longer entered, read only for old months.</summary>
    public static readonly string[] LegacyEmployeeLevelCodes = ["levelExecutive", "levelManager", "levelStaff"];

    /// <summary>
    /// Overwrites <see cref="Code"/> in the HR_METRICS values when the existing staff figure is entered, and fills
    /// <see cref="OfficialCode"/> of an old month from its levels.
    /// </summary>
    public static void Apply(Dictionary<string, decimal> values)
    {
        if (values.TryGetValue(ExistingCode, out var existing))
            values[Code] = existing;
        if (!values.ContainsKey(OfficialCode) && LegacyEmployeeLevelCodes.Any(values.ContainsKey))
            values[OfficialCode] = LegacyEmployeeLevelCodes.Sum(code => values.GetValueOrDefault(code));
    }
}
