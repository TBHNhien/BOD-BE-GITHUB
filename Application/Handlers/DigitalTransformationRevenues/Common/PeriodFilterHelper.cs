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
                return (new DateOnly(year.Value, startMonth, 1), new DateOnly(year.Value, startMonth + 2, 1));
            }

            return (new DateOnly(year.Value, 1, 1), new DateOnly(year.Value, 12, 1));
        }

        return (from, to);
    }
}
