namespace Domain.Enums;

/// <summary>One manual-entry form per month. A section owns its metric codes, notes and audit stamps.</summary>
public enum MonthlyMetricSection
{
    FINANCE = 1,
    BALANCE_SHEET = 2,
    CASH_FUND = 3,
    HR_METRICS = 4,
    /// <summary>No longer entered (07/12/2026). Kept so rows saved earlier still map.</summary>
    HIRING_PLAN = 5,
    PERSONNEL_COST = 6,
    SAAS_COST = 7
}

/// <summary>Book-closing state of a month. Only the BALANCE_SHEET section carries it.</summary>
public enum AccountingClosingStatus
{
    OPEN = 1,
    CLOSING = 2,
    CLOSED = 3
}

public enum PlannedExpenseApprovalStatus
{
    PENDING = 1,
    APPROVED = 2,
    REJECTED = 3
}

public enum PaymentMilestoneStatus
{
    PLANNED = 1,
    INVOICED = 2,
    PAID = 3
}

public enum SaasPlanTier
{
    STARTER = 1,
    PRO = 2,
    ENTERPRISE = 3
}

public enum SaasSubscriptionStatus
{
    ACTIVE = 1,
    CANCELED = 2,
    NEW = 3,
    RENEWED = 4,
    INACTIVE = 5
}

public static class SaasSubscriptionStatusExtensions
{
    public static readonly SaasSubscriptionStatus[] OperationalStatuses =
    [
        SaasSubscriptionStatus.NEW,
        SaasSubscriptionStatus.ACTIVE,
        SaasSubscriptionStatus.RENEWED
    ];

    public static bool IsOperational(this SaasSubscriptionStatus status) =>
        status is SaasSubscriptionStatus.NEW or SaasSubscriptionStatus.ACTIVE or SaasSubscriptionStatus.RENEWED;
}

public enum SaasBillingCycle
{
    MONTHLY = 1,
    QUARTERLY = 2,
    YEARLY = 3,
    ONE_TIME = 4
}

public static class SaasBillingCycleExtensions
{
    public static int GetMonths(this SaasBillingCycle billingCycle) => billingCycle switch
    {
        SaasBillingCycle.QUARTERLY => 3,
        SaasBillingCycle.YEARLY => 12,
        SaasBillingCycle.ONE_TIME => 0,
        _ => 1
    };

    public static decimal? ToMonthlyAmount(this SaasBillingCycle billingCycle, decimal? price) =>
        price.HasValue && billingCycle != SaasBillingCycle.ONE_TIME
            ? billingCycle == SaasBillingCycle.MONTHLY
                ? price.Value
                : Math.Round(price.Value / billingCycle.GetMonths(), 2, MidpointRounding.AwayFromZero)
            : null;
}

public enum SaasContractStatus
{
    CONFIRMED = 1,
    CANCELED = 2
}

public enum SaasPaymentScheduleStatus
{
    UNPAID = 1,
    PARTIAL = 2,
    PAID = 3
}
