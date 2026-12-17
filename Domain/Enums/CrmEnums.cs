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
            nameof(CrmLeadNeedType.PROJECT) => "Dự Án",
            nameof(CrmLeadNeedType.SAAS) => "MebiOS",
            nameof(CrmLeadNeedType.DIGITAL_TRANSFORMATION) => "CĐS",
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
    [Obsolete("Đã bỏ bước Đánh Giá Cơ Hội — giữ để đọc dữ liệu cũ từ DB, chuẩn hóa về DISCOVERY.")]
    EVALUATION,
    PROPOSAL,
    QUOTATION,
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
        CrmPipelineStage.PROPOSAL,
        CrmPipelineStage.QUOTATION,
        CrmPipelineStage.NEGOTIATION
    ];

#pragma warning disable CS0618
    public static readonly CrmPipelineStage[] OpenStagesWithLegacy =
    [
        CrmPipelineStage.DISCOVERY,
        CrmPipelineStage.EVALUATION,
        CrmPipelineStage.PROPOSAL,
        CrmPipelineStage.QUOTATION,
        CrmPipelineStage.NEGOTIATION
    ];

    public static CrmPipelineStage Normalize(this CrmPipelineStage stage) =>
        stage == CrmPipelineStage.EVALUATION ? CrmPipelineStage.DISCOVERY : stage;

    public static bool IsActiveOpen(this CrmPipelineStage stage) =>
        stage is CrmPipelineStage.DISCOVERY
            or CrmPipelineStage.PROPOSAL
            or CrmPipelineStage.QUOTATION
            or CrmPipelineStage.NEGOTIATION;

    public static bool IsOpen(this CrmPipelineStage stage) =>
        stage is CrmPipelineStage.DISCOVERY
            or CrmPipelineStage.EVALUATION
            or CrmPipelineStage.PROPOSAL
            or CrmPipelineStage.QUOTATION
            or CrmPipelineStage.NEGOTIATION;

    public static CrmWorkflowStep ToWorkflowStep(this CrmPipelineStage stage) => stage switch
    {
        CrmPipelineStage.DISCOVERY => CrmWorkflowStep.QUALIFY,
        CrmPipelineStage.EVALUATION => CrmWorkflowStep.QUALIFY,
        CrmPipelineStage.PROPOSAL => CrmWorkflowStep.PROPOSAL,
        CrmPipelineStage.QUOTATION => CrmWorkflowStep.PROPOSAL,
        CrmPipelineStage.NEGOTIATION => CrmWorkflowStep.NEGOTIATE,
        CrmPipelineStage.CLOSED_WON => CrmWorkflowStep.CONTRACT,
        _ => CrmWorkflowStep.QUALIFY
    };

    public static int GetDefaultProbability(this CrmPipelineStage stage) => stage switch
    {
        CrmPipelineStage.DISCOVERY => 20,
        CrmPipelineStage.EVALUATION => 20,
        CrmPipelineStage.PROPOSAL => 40,
        CrmPipelineStage.QUOTATION => 60,
        CrmPipelineStage.NEGOTIATION => 80,
        CrmPipelineStage.CLOSED_WON => 100,
        CrmPipelineStage.CLOSED_LOST => 0,
        _ => 20
    };

    public static string GetDisplayLabel(this CrmPipelineStage stage) => stage switch
    {
        CrmPipelineStage.DISCOVERY => "Xác Định Nhu Cầu",
        CrmPipelineStage.EVALUATION => "Xác Định Nhu Cầu",
        CrmPipelineStage.PROPOSAL => "Đề Xuất Giải Pháp",
        CrmPipelineStage.QUOTATION => "Gửi Báo Giá",
        CrmPipelineStage.NEGOTIATION => "Đàm Phán",
        CrmPipelineStage.CLOSED_WON => "Chốt Thắng",
        CrmPipelineStage.CLOSED_LOST => "Không Thành Công",
        _ => stage.ToString()
    };
#pragma warning restore CS0618
}
