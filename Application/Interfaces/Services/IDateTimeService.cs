namespace Application.Interfaces.Services;

public interface IDateTimeService
{
    DateTime UtcNow { get; }
    DateTimeOffset OffsetUtcNow { get; }

    DateTime SeaNow { get; }
    DateTimeOffset OffsetSeaNow();

    DateTime ConvertUtcToSea(DateTime utcDateTime);

    (DateTime First, DateTime Last) GetCurrentMonthRange();
    (DateTime Start, DateTime End) GetCurrentWeekRange();

    (DateTime Prev, DateTime Current, DateTime Next) GetMonthTriplet();
}