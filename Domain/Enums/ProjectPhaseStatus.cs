namespace Domain.Enums;

public enum ProjectPhaseStatus
{
    PLANNED,
    IN_PROGRESS,
    PENDING_ACCEPTANCE,
    ACCEPTED,
    ON_HOLD,
    CANCELLED,
    NOT_ACCEPTED,
    UAT,
    PARTIALLY_ACCEPTED
}

public static class ProjectPhaseStatuses
{
    public static readonly string[] Editable = [nameof(ProjectPhaseStatus.NOT_ACCEPTED), nameof(ProjectPhaseStatus.UAT),
        nameof(ProjectPhaseStatus.PENDING_ACCEPTANCE), nameof(ProjectPhaseStatus.PARTIALLY_ACCEPTED), nameof(ProjectPhaseStatus.ACCEPTED)];
}
