namespace Domain.Enums;

public enum CrmLeadSource
{
    WEBSITE,
    MANUAL,
    IMPORT,
    OCR,
    REFERRAL,
    EVENT,
    OTHER
}

public enum CrmLeadPriority
{
    HIGH,
    MEDIUM,
    LOW
}

public enum CrmLeadStatus
{
    NEW,
    CONTACTED,
    QUALIFIED,
    CONVERTED,
    DISQUALIFIED
}

public enum CrmLeadNeedType
{
    PROJECT,
    SAAS,
    DIGITAL_TRANSFORMATION,
    OTHER
}

public static class CrmLeadNeedTypeExtensions
{
    public static string? Normalize(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var upper = raw.Trim().ToUpperInvariant();
        return upper == "OTHERS" ? nameof(CrmLeadNeedType.OTHER) : upper;
    }

    public static bool IsValidOrEmpty(string? raw)
    {
        var normalized = Normalize(raw);
        return normalized == null || Enum.TryParse<CrmLeadNeedType>(normalized, ignoreCase: false, out _);
    }

    public static string? GetDisplayLabel(string? raw)
    {
        var normalized = Normalize(raw);
        if (normalized == null) return null;
        return normalized switch
        {
            nameof(CrmLeadNeedType.PROJECT) => "Dự án",
            nameof(CrmLeadNeedType.SAAS) => "SaaS",
            nameof(CrmLeadNeedType.DIGITAL_TRANSFORMATION) => "Chuyển đổi số",
            nameof(CrmLeadNeedType.OTHER) => "Khác",
            _ => raw!.Trim()
        };
    }
}

public enum CrmOpportunityType
{
    NEW_BUSINESS,
    CROSS_SELL,
    UPSELL
}

public enum CrmPipelineStage
{
    DISCOVERY,
    EVALUATION,
    PROPOSAL,
    NEGOTIATION,
    CLOSED_WON,
    CLOSED_LOST
}

public enum CrmWorkflowStep
{
    QUALIFY,
    PROPOSAL,
    NEGOTIATE,
    CONTRACT
}

public static class CrmPipelineStageExtensions
{
    public static readonly CrmPipelineStage[] OpenStages =
    [
        CrmPipelineStage.DISCOVERY,
        CrmPipelineStage.EVALUATION,
        CrmPipelineStage.PROPOSAL,
        CrmPipelineStage.NEGOTIATION
    ];

    public static bool IsOpen(this CrmPipelineStage stage) =>
        stage is CrmPipelineStage.DISCOVERY
            or CrmPipelineStage.EVALUATION
            or CrmPipelineStage.PROPOSAL
            or CrmPipelineStage.NEGOTIATION;

    public static CrmWorkflowStep ToWorkflowStep(this CrmPipelineStage stage) => stage switch
    {
        CrmPipelineStage.DISCOVERY => CrmWorkflowStep.QUALIFY,
        CrmPipelineStage.EVALUATION => CrmWorkflowStep.QUALIFY,
        CrmPipelineStage.PROPOSAL => CrmWorkflowStep.PROPOSAL,
        CrmPipelineStage.NEGOTIATION => CrmWorkflowStep.NEGOTIATE,
        CrmPipelineStage.CLOSED_WON => CrmWorkflowStep.CONTRACT,
        _ => CrmWorkflowStep.QUALIFY
    };

    public static int GetDefaultProbability(this CrmPipelineStage stage) => stage switch
    {
        CrmPipelineStage.DISCOVERY => 20,
        CrmPipelineStage.EVALUATION => 40,
        CrmPipelineStage.PROPOSAL => 60,
        CrmPipelineStage.NEGOTIATION => 80,
        CrmPipelineStage.CLOSED_WON => 100,
        CrmPipelineStage.CLOSED_LOST => 0,
        _ => 20
    };

    public static string GetDisplayLabel(this CrmPipelineStage stage) => stage switch
    {
        CrmPipelineStage.DISCOVERY => "Khám phá",
        CrmPipelineStage.EVALUATION => "Đánh giá",
        CrmPipelineStage.PROPOSAL => "Đề xuất",
        CrmPipelineStage.NEGOTIATION => "Đàm phán",
        CrmPipelineStage.CLOSED_WON => "Đã ký hợp đồng",
        CrmPipelineStage.CLOSED_LOST => "Thất bại",
        _ => stage.ToString()
    };
}
