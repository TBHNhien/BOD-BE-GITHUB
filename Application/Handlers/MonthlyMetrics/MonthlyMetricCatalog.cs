using Domain.Enums;

namespace Application.Handlers.MonthlyMetrics;

/// <summary>How a metric rolls up from months to a quarter or a year.</summary>
public enum MonthlyMetricKind
{
    /// <summary>Activity during the month. A period is the sum of its months.</summary>
    Flow,
    /// <summary>A balance at month end. A period takes its last entered month.</summary>
    Stock,
    /// <summary>A percentage or score. A period takes its last entered month.</summary>
    Ratio
}

public sealed record MonthlyMetricDefinition(
    string Code, MonthlyMetricSection Section, MonthlyMetricKind Kind, decimal Min, decimal Max);

/// <summary>
/// The only place that lists which figures a user may enter for a section. A new figure is added here
/// and needs no schema change.
/// </summary>
public static class MonthlyMetricCatalog
{
    // Stays within the range a JavaScript client reads without losing precision.
    private const decimal MaxMoney = 999_999_999_999_999.99m;

    private static readonly MonthlyMetricDefinition[] Definitions =
    [
        Money(MonthlyMetricSection.FINANCE, "revenueProject"),
        Money(MonthlyMetricSection.FINANCE, "revenueSaas"),
        Money(MonthlyMetricSection.FINANCE, "revenueService"),
        Money(MonthlyMetricSection.FINANCE, "revenueOther"),
        Money(MonthlyMetricSection.FINANCE, "cogsProject"),
        Money(MonthlyMetricSection.FINANCE, "cogsSaas"),
        Money(MonthlyMetricSection.FINANCE, "cogsService"),
        Money(MonthlyMetricSection.FINANCE, "cogsOther"),
        Money(MonthlyMetricSection.FINANCE, "taxAmount"),
        // Tổng toàn công ty nhập tay theo tháng (họp BOD 07/12/2026). Không cộng từ các mã thành phần ở trên.
        Money(MonthlyMetricSection.FINANCE, "revenueTotal"),
        Money(MonthlyMetricSection.FINANCE, "costTotal"),

        Balance(MonthlyMetricSection.BALANCE_SHEET, "currentAssets"),
        Balance(MonthlyMetricSection.BALANCE_SHEET, "nonCurrentAssets"),
        Balance(MonthlyMetricSection.BALANCE_SHEET, "currentLiabilities"),
        Balance(MonthlyMetricSection.BALANCE_SHEET, "longTermLiabilities"),
        // Accumulated losses can push equity below zero.
        new("equity", MonthlyMetricSection.BALANCE_SHEET, MonthlyMetricKind.Stock, -MaxMoney, MaxMoney),

        Balance(MonthlyMetricSection.CASH_FUND, "bankBalance"),
        Balance(MonthlyMetricSection.CASH_FUND, "cashOnHand"),
        new("operatingReserveMonths", MonthlyMetricSection.CASH_FUND, MonthlyMetricKind.Stock, 0m, 999m),

        new("trainingHours", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Flow, 0m, 1_000_000m),
        new("mandatoryTrainingPercent", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Ratio, 0m, 100m),
        new("enps", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Ratio, -100m, 100m),
        new("headcount", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Stock, 0m, 1_000_000m),
        new("hires", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Flow, 0m, 100_000m),
        new("leavers", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Flow, 0m, 100_000m),
        new("tenureUnder1", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Stock, 0m, 1_000_000m),
        new("tenureFrom1To2", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Stock, 0m, 1_000_000m),
        new("tenureOver2", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Stock, 0m, 1_000_000m),
        // 4 mốc thâm niên liên tục theo họp BOD 04/12/2026 (3 mốc cũ ở trên giữ để đọc dữ liệu cũ).
        new("tenureUnder3Months", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Stock, 0m, 1_000_000m),
        new("tenure3To6Months", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Stock, 0m, 1_000_000m),
        new("tenure6To12Months", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Stock, 0m, 1_000_000m),
        new("tenureOver1Year", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Stock, 0m, 1_000_000m),
        new("deptKD", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Stock, 0m, 1_000_000m),
        new("deptSP", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Stock, 0m, 1_000_000m),
        new("deptCN", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Stock, 0m, 1_000_000m),
        new("deptTK", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Stock, 0m, 1_000_000m),
        new("deptVH", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Stock, 0m, 1_000_000m),
        new("deptTC", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Stock, 0m, 1_000_000m),
        new("levelExecutive", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Stock, 0m, 1_000_000m),
        new("levelManager", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Stock, 0m, 1_000_000m),
        new("levelStaff", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Stock, 0m, 1_000_000m),

        new("plannedHires", MonthlyMetricSection.HIRING_PLAN, MonthlyMetricKind.Flow, 0m, 100_000m),

        Money(MonthlyMetricSection.PERSONNEL_COST, "baseSalary"),
        Money(MonthlyMetricSection.PERSONNEL_COST, "bonusAllowance"),
        Money(MonthlyMetricSection.PERSONNEL_COST, "insuranceWelfare"),
        Money(MonthlyMetricSection.PERSONNEL_COST, "trainingRecruiting"),

        Money(MonthlyMetricSection.SAAS_COST, "infrastructure"),
        Money(MonthlyMetricSection.SAAS_COST, "support"),
        Money(MonthlyMetricSection.SAAS_COST, "rnd"),
        Money(MonthlyMetricSection.SAAS_COST, "other")
    ];

    private static readonly Dictionary<MonthlyMetricSection, Dictionary<string, MonthlyMetricDefinition>> BySection =
        Definitions.GroupBy(x => x.Section)
            .ToDictionary(g => g.Key, g => g.ToDictionary(x => x.Code, StringComparer.Ordinal));

    public static IReadOnlyList<MonthlyMetricDefinition> All => Definitions;

    public static MonthlyMetricDefinition? Find(MonthlyMetricSection section, string code) =>
        BySection.TryGetValue(section, out var codes) && codes.TryGetValue(code, out var definition)
            ? definition
            : null;

    public static IEnumerable<string> CodesOf(MonthlyMetricSection section) =>
        BySection.TryGetValue(section, out var codes) ? codes.Keys : [];

    private static MonthlyMetricDefinition Money(MonthlyMetricSection section, string code) =>
        new(code, section, MonthlyMetricKind.Flow, 0m, MaxMoney);

    private static MonthlyMetricDefinition Balance(MonthlyMetricSection section, string code) =>
        new(code, section, MonthlyMetricKind.Stock, 0m, MaxMoney);
}
