using System.Globalization;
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
        Money(MonthlyMetricSection.FINANCE, "revenueTraining"),
        Money(MonthlyMetricSection.FINANCE, "revenueOther"),
        Money(MonthlyMetricSection.FINANCE, "cogsProject"),
        Money(MonthlyMetricSection.FINANCE, "cogsSaas"),
        Money(MonthlyMetricSection.FINANCE, "cogsService"),
        Money(MonthlyMetricSection.FINANCE, "cogsOther"),
        Money(MonthlyMetricSection.FINANCE, "taxAmount"),
        // Tổng doanh thu toàn công ty nhập tay theo tháng (họp BOD 07/12/2026). Không cộng từ các mã thành phần ở trên.
        // Chi phí tổng không nhập: BE lấy Chi phí doanh nghiệp của tháng (lưới Chi Phí Năm, không cộng giá vốn) khi đọc, trả dưới mã costTotal (xem MonthlyCostTotal).
        Money(MonthlyMetricSection.FINANCE, "revenueTotal"),
        Money(MonthlyMetricSection.FINANCE, "opportunityTotal"),

        Balance(MonthlyMetricSection.BALANCE_SHEET, "currentAssets"),
        Balance(MonthlyMetricSection.BALANCE_SHEET, "nonCurrentAssets"),
        Balance(MonthlyMetricSection.BALANCE_SHEET, "currentLiabilities"),
        Balance(MonthlyMetricSection.BALANCE_SHEET, "longTermLiabilities"),
        // Accumulated losses can push equity below zero.
        new("equity", MonthlyMetricSection.BALANCE_SHEET, MonthlyMetricKind.Stock, -MaxMoney, MaxMoney),

        Balance(MonthlyMetricSection.CASH_FUND, "bankBalance"),
        Balance(MonthlyMetricSection.CASH_FUND, "cashOnHand"),
        // "Cho mượn quỹ" thay "Số tháng dự phòng" (operatingReserveMonths) theo họp BOD 16/12/2026; số cũ đã lưu vẫn đọc được.
        Balance(MonthlyMetricSection.CASH_FUND, "fundLoan"),

        // Giờ đào tạo, % đào tạo bắt buộc, eNPS và kế hoạch tuyển (HIRING_PLAN) đã bỏ 07/12/2026: không màn nào hiển thị.
        // headcount is computed from existingHeadcount + hires on save and read (see MonthlyHeadcount).
        new("headcount", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Stock, 0m, 1_000_000m),
        new("existingHeadcount", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Stock, 0m, 1_000_000m),
        new("hires", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Flow, 0m, 100_000m),
        new("leavers", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Flow, 0m, 100_000m),
        // 4 mốc thâm niên theo họp BOD 04/12/2026. Mốc cũ và số theo phòng ban đã bỏ; số đã lưu vẫn đọc được vì đọc không qua danh mục.
        new("tenureUnder3Months", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Stock, 0m, 1_000_000m),
        new("tenure3To6Months", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Stock, 0m, 1_000_000m),
        new("tenure6To12Months", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Stock, 0m, 1_000_000m),
        new("tenureOver1Year", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Stock, 0m, 1_000_000m),
        new("levelExecutive", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Stock, 0m, 1_000_000m),
        new("levelManager", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Stock, 0m, 1_000_000m),
        new("levelStaff", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Stock, 0m, 1_000_000m),
        new("levelContractor", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Stock, 0m, 1_000_000m),
        new("levelIntern", MonthlyMetricSection.HR_METRICS, MonthlyMetricKind.Stock, 0m, 1_000_000m),

        // Total personnel cost is not typed in: BE reads monthly company expenses under category PERSONNEL
        // and returns it under code personnelCostTotal (see MonthlyPersonnelCostTotal).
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

    public const string OrgUnitMetricPrefix = "dept:";
    public const decimal MaxOrgUnitHeadcount = 1_000_000m;

    public static IReadOnlyList<MonthlyMetricDefinition> All => Definitions;

    public static string OrgUnitMetricCode(ulong orgUnitId) => $"{OrgUnitMetricPrefix}{orgUnitId}";

    public static bool TryParseOrgUnitMetricCode(string code, out ulong orgUnitId)
    {
        orgUnitId = 0;
        if (!code.StartsWith(OrgUnitMetricPrefix, StringComparison.Ordinal))
            return false;

        var rawId = code.AsSpan(OrgUnitMetricPrefix.Length);
        if (rawId.Length == 0 || (rawId.Length > 1 && rawId[0] == '0'))
            return false;

        return ulong.TryParse(rawId, NumberStyles.None, CultureInfo.InvariantCulture, out orgUnitId)
               && orgUnitId >= 1UL
               && orgUnitId <= (ulong)long.MaxValue;
    }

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
