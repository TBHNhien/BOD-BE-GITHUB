using Application.Handlers.Hr.DTOs;
using Application.Handlers.MonthlyMetrics;

namespace Application.Handlers.Hr;

/// <summary>Builds the ready-to-render workforce figures of a period, from monthly entries or from HRM employees.</summary>
public static class HrWorkforceCalculator
{
    public record Figures(
        decimal? Headcount,
        decimal? NewHires,
        decimal? Resignations,
        decimal? EmployeeCount = null,
        decimal? NonEmployeeCount = null);

    /// <summary>
    /// Figures of the HR_METRICS entries (first day of month → values). Null when the period has nothing entered.
    /// Hires and leavers are summed over the period; headcount takes the latest entered month up to the period end
    /// and the official staff figure is that of the same month, so an older split is never mixed with a newer headcount.
    /// </summary>
    public static HrWorkforceDto? FromEntries(
        IReadOnlyDictionary<DateOnly, Dictionary<string, decimal>> entries,
        DateOnly from, DateOnly to, DateOnly compareFrom, DateOnly compareTo)
    {
        foreach (var values in entries.Values)
            MonthlyHeadcount.Apply(values);

        var current = FiguresOf(entries, from, to);
        if (current is { Headcount: null, NewHires: null, Resignations: null, EmployeeCount: null, NonEmployeeCount: null })
            return null;

        var monthly = new List<HrMonthlyPointDto>();
        // Tối đa 24 tháng, giống biểu đồ tháng lấy từ HRM.
        for (var month = MonthStart(from); month <= to && monthly.Count < 24; month = month.AddMonths(1))
        {
            var point = FiguresOf(entries, month, month);
            monthly.Add(new HrMonthlyPointDto
            {
                Month = month,
                Headcount = (int)(point.Headcount ?? 0m),
                EmployeeCount = (int)(point.EmployeeCount ?? 0m),
                NonEmployeeCount = (int)(point.NonEmployeeCount ?? 0m),
                NewHires = (int)(point.NewHires ?? 0m),
                Resignations = (int)(point.Resignations ?? 0m),
                AttritionPercent = Attrition(point) ?? 0m
            });
        }

        return Build(true, current, FiguresOf(entries, compareFrom, compareTo), monthly);
    }

    public static HrWorkforceDto Build(
        bool isEntered, Figures current, Figures previous, List<HrMonthlyPointDto> monthly)
    {
        var attrition = Attrition(current);
        var previousAttrition = Attrition(previous);
        decimal? classified = current.EmployeeCount is null && current.NonEmployeeCount is null
            ? null
            : (current.EmployeeCount ?? 0m) + (current.NonEmployeeCount ?? 0m);
        var existing = current.Headcount ?? classified;

        return new HrWorkforceDto
        {
            IsEntered = isEntered,
            Headcount = current.Headcount,
            ExistingHeadcount = existing,
            UnclassifiedCount = existing is null ? null : Math.Max(0m, existing.Value - (classified ?? 0m)),
            EmployeeCount = current.EmployeeCount,
            NonEmployeeCount = current.NonEmployeeCount,
            NewHires = current.NewHires,
            Resignations = current.Resignations,
            AttritionPercent = attrition,
            PreviousNewHires = previous.NewHires,
            PreviousResignations = previous.Resignations,
            HeadcountDeltaPercent = DeltaPercent(current.Headcount, previous.Headcount),
            NewHiresDeltaPercent = DeltaPercent(current.NewHires, previous.NewHires),
            ResignationsDeltaPercent = DeltaPercent(current.Resignations, previous.Resignations),
            AttritionDeltaPoints = attrition is null || previousAttrition is null
                ? null
                : Round1(attrition.Value - previousAttrition.Value),
            Monthly = monthly
        };
    }

    private static Figures FiguresOf(
        IReadOnlyDictionary<DateOnly, Dictionary<string, decimal>> entries, DateOnly from, DateOnly to)
    {
        var start = MonthStart(from);
        var inPeriod = entries.Where(x => x.Key >= start && x.Key <= to).Select(x => x.Value).ToList();
        var latest = entries
            .Where(x => x.Key <= to && x.Value.ContainsKey(MonthlyHeadcount.Code))
            .OrderByDescending(x => x.Key)
            .Select(x => x.Value)
            .FirstOrDefault();
        var source = latest ?? entries
            .Where(x => x.Key <= to && x.Value.ContainsKey(MonthlyHeadcount.OfficialCode))
            .OrderByDescending(x => x.Key)
            .Select(x => x.Value)
            .FirstOrDefault();
        decimal? headcount = latest?[MonthlyHeadcount.Code];
        decimal? official = source is not null && source.TryGetValue(MonthlyHeadcount.OfficialCode, out var entered)
            ? entered
            : null;

        return new Figures(
            headcount,
            Sum(inPeriod, MonthlyHeadcount.HiresCode),
            Sum(inPeriod, MonthlyHeadcount.LeaversCode),
            official,
            // Không chính thức = Hiện hữu − Chính thức; tháng cũ có thể còn chính thức lớn hơn hiện hữu.
            headcount is null || official is null ? null : Math.Max(0m, headcount.Value - official.Value));
    }

    private static decimal? Sum(List<Dictionary<string, decimal>> months, string code)
    {
        var entered = months.Where(x => x.ContainsKey(code)).ToList();
        return entered.Count == 0 ? null : entered.Sum(x => x[code]);
    }

    private static decimal? Attrition(Figures figures) =>
        figures is { Headcount: > 0m, Resignations: not null }
            ? Round1(figures.Resignations.Value / figures.Headcount.Value * 100m)
            : null;

    private static decimal? DeltaPercent(decimal? current, decimal? previous) =>
        current is null || previous is null or 0m
            ? null
            : Round1((current.Value - previous.Value) / Math.Abs(previous.Value) * 100m);

    private static decimal Round1(decimal value) => Math.Round(value, 1, MidpointRounding.AwayFromZero);

    private static DateOnly MonthStart(DateOnly day) => new(day.Year, day.Month, 1);
}
