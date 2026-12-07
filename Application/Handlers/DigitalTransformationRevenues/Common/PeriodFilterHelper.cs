namespace Application.Handlers.DigitalTransformationRevenues.Common;

internal static class PeriodFilterHelper
{
    public static (DateOnly? From, DateOnly? To) Resolve(
        DateOnly? from,
        DateOnly? to,
        int? year,
        int? quarter)
    {
        if (year.HasValue)
        {
            if (quarter.HasValue)
            {
                var startMonth = (quarter.Value - 1) * 3 + 1;
                var endMonth = startMonth + 2;
                return (
                    new DateOnly(year.Value, startMonth, 1),
                    new DateOnly(year.Value, endMonth, DateTime.DaysInMonth(year.Value, endMonth)));
            }

            return (new DateOnly(year.Value, 1, 1), new DateOnly(year.Value, 12, 31));
        }

        if (from.HasValue && to.HasValue && from.Value == to.Value && from.Value.Day == 1)
        {
            return (
                from.Value,
                new DateOnly(to.Value.Year, to.Value.Month, DateTime.DaysInMonth(to.Value.Year, to.Value.Month)));
        }

        return (from, to);
    }
}
