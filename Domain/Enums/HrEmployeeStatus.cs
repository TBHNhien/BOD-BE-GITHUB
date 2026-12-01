namespace Domain.Enums;

public enum HrEmployeeStatus
{
    ACTIVE,
    ONBOARDING,
    OFFBOARDING,
    ON_LEAVE,
    TERMINATED,
    INACTIVE
}

public static class HrEmployeeStatusExtensions
{
    public static readonly HrEmployeeStatus[] HeadcountStatuses =
    [
        HrEmployeeStatus.ACTIVE,
        HrEmployeeStatus.ONBOARDING,
        HrEmployeeStatus.OFFBOARDING,
        HrEmployeeStatus.ON_LEAVE
    ];

    public static readonly HrEmployeeStatus[] ResignedStatuses =
    [
        HrEmployeeStatus.TERMINATED,
        HrEmployeeStatus.INACTIVE
    ];

    public static bool CountsTowardHeadcount(this HrEmployeeStatus status) =>
        status is HrEmployeeStatus.ACTIVE
            or HrEmployeeStatus.ONBOARDING
            or HrEmployeeStatus.OFFBOARDING
            or HrEmployeeStatus.ON_LEAVE;

    public static bool IsResignedOrInactive(this HrEmployeeStatus status) =>
        status is HrEmployeeStatus.TERMINATED or HrEmployeeStatus.INACTIVE;
}
