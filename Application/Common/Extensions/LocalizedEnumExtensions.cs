using Application.Common.Localization;
using Domain.Enums;

namespace Application.Common.Extensions;

public static class LocalizedEnumExtensions
{
    public static string? GetLocalizedDisplayLabel(string? rawNeedType)
    {
        var normalized = CrmLeadNeedTypeExtensions.Normalize(rawNeedType);
        if (normalized == null) return null;
        return normalized switch
        {
            nameof(CrmLeadNeedType.PROJECT) => L.Get("CrmNeedType_Project"),
            nameof(CrmLeadNeedType.SAAS) => L.Get("CrmNeedType_Saas"),
            nameof(CrmLeadNeedType.DIGITAL_TRANSFORMATION) => L.Get("CrmNeedType_DigitalTransformation"),
            nameof(CrmLeadNeedType.OTHER) => L.Get("CrmNeedType_Other"),
            _ => rawNeedType!.Trim()
        };
    }

    public static string GetLocalizedDisplayLabel(this CrmPipelineStage stage)
    {
#pragma warning disable CS0618
        return stage switch
        {
            CrmPipelineStage.DISCOVERY => L.Get("CrmStage_Discovery"),
            CrmPipelineStage.EVALUATION => L.Get("CrmStage_Discovery"),
            CrmPipelineStage.PROPOSAL => L.Get("CrmStage_Proposal"),
            CrmPipelineStage.QUOTATION => L.Get("CrmStage_Quotation"),
            CrmPipelineStage.NEGOTIATION => L.Get("CrmStage_Negotiation"),
            CrmPipelineStage.CLOSED_WON => L.Get("CrmStage_ClosedWon"),
            CrmPipelineStage.CLOSED_LOST => L.Get("CrmStage_ClosedLost"),
            _ => stage.ToString()
        };
#pragma warning restore CS0618
    }

    public static string GetLocalizedDisplayLabel(this DocumentAccessLevel level) => level switch
    {
        DocumentAccessLevel.ALL => L.Get("DocumentAccessLevel_All"),
        DocumentAccessLevel.MANAGER => L.Get("DocumentAccessLevel_Manager"),
        DocumentAccessLevel.ADMIN => L.Get("DocumentAccessLevel_Admin"),
        DocumentAccessLevel.SUPER_ADMIN => L.Get("DocumentAccessLevel_SuperAdmin"),
        _ => level.ToString()
    };
}
