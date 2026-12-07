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
    CANCELED = 2
}
