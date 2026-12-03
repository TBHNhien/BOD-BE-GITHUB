namespace Domain.Enums;

public enum DashboardCompareMode
{
    /// <summary>Same month or quarter one year earlier. Removes seasonality.</summary>
    SamePeriodLastYear = 1,
    /// <summary>The month or quarter right before the selected one.</summary>
    PreviousPeriod = 2
}
