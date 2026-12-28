using System.Text.Json.Serialization;

namespace Application.Handlers.Aop.DTOs;

#region Lookups

public sealed record AopLookupsResponse(
    List<AopExpenseCategoryItemDto> ExpenseCategories,
    List<AopRevenueSourceItemDto> RevenueSources);

public sealed record AopExpenseCategoryItemDto(
    ulong Id,
    string Code,
    string Name,
    int SortOrder,
    bool IsActive);

public sealed record AopRevenueSourceItemDto(
    string Code,
    string Name,
    int SortOrder);

#endregion

#region Plan (GET / PUT)

public sealed record AopPlanResponse(
    ulong? Id,
    int Year,
    string Currency,
    string CompanyCode,
    string? Version,
    DateTime? CreatedAt,
    string? CreatedBy,
    DateTime? UpdatedAt,
    string? UpdatedBy,
    List<AopPlanMonthDto> Months,
    List<AopDocumentDto> Documents,
    AopSummaryDto? Summary = null);

public sealed record AopPlanMonthDto(
    int Month,
    List<AopPlanRevenueDto> Revenues,
    List<AopPlanExpenseDto> Expenses,
    List<AopDocumentDto> Documents,
    string Note);

public sealed record AopPlanRevenueDto(
    ulong? Id,
    string SourceCode,
    string Name,
    int SortOrder,
    string? AmountVnd);

public sealed record AopPlanExpenseDto(
    ulong? Id,
    ulong CategoryId,
    string CategoryCode,
    string Name,
    int SortOrder,
    string? AmountVnd);

public sealed record AopDocumentDto(
    ulong Id,
    ulong PlanId,
    int Month,
    string Group,
    string DisplayName,
    ulong FileId,
    string OriginalFileName,
    string ContentType,
    long SizeBytes,
    DateTime UploadedAt,
    string? UploadedBy,
    bool CanPreview,
    string DownloadUrl);

public sealed record AopStagedFileDto(
    ulong Id,
    string FileName,
    string ContentType,
    long SizeBytes,
    bool CanPreview,
    string DownloadUrl);

public sealed record AopDocumentUploadResponse(
    int Year,
    int Month,
    List<AopStagedFileDto> Files);

#endregion

#region Save Payload (PUT JSON)

public sealed class SaveAopPlanPayload
{
    public string? ExpectedVersion { get; set; }
    public List<SaveAopPlanMonthInput> Months { get; set; } = [];
}

public sealed class SaveAopPlanMonthInput
{
    public int Month { get; set; }
    public List<SaveAopPlanRevenueInput> Revenues { get; set; } = [];
    public List<SaveAopPlanExpenseInput> Expenses { get; set; } = [];
    public string? Note { get; set; }
}

public sealed class SaveAopPlanRevenueInput
{
    public string SourceCode { get; set; } = string.Empty;
    public string? AmountVnd { get; set; }
}

public sealed class SaveAopPlanExpenseInput
{
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public ulong? Id { get; set; }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public ulong CategoryId { get; set; }

    public string? CategoryCode { get; set; }
    public string? AmountVnd { get; set; }
}

#endregion

#region Report

public sealed record AopReportResponse(
    int Year,
    string Period,
    int? Month,
    string Currency,
    ulong? PlanId,
    string? Version,
    DateTime? UpdatedAt,
    AopSummaryDto Summary,
    List<AopRevenueStructureItemDto> RevenueStructure,
    List<AopExpenseStructureItemDto> ExpenseStructure,
    List<AopReportMonthItemDto> Months,
    AopMonthlyDetailDto? MonthlyDetail,
    List<AopDocumentDto> Documents);

public sealed record AopSummaryDto(
    string? ExpectedRevenueVnd,
    string? PlannedExpenseVnd,
    string? PlannedBalanceVnd,
    bool HasRevenueData,
    bool HasExpenseData,
    bool IsBalanceAvailable,
    int EnteredRevenueSourceCount,
    int EnteredExpenseCategoryCount,
    int EnteredMonthCount,
    int FullyEnteredMonthCount);

public sealed record AopRevenueStructureItemDto(
    string SourceCode,
    string Name,
    int SortOrder,
    string? AmountVnd,
    decimal Percentage,
    bool HasData);

public sealed record AopExpenseStructureItemDto(
    ulong CategoryId,
    string CategoryCode,
    string Name,
    int SortOrder,
    string? AmountVnd,
    decimal Percentage,
    bool HasData);

public sealed record AopReportMonthItemDto(
    int Month,
    string? ExpectedRevenueVnd,
    string? PlannedExpenseVnd,
    string? PlannedBalanceVnd,
    bool HasRevenueData,
    bool HasExpenseData,
    bool IsBalanceAvailable,
    AopLargestExpenseDto? LargestExpense,
    int DocumentCount);

public sealed record AopLargestExpenseDto(
    ulong CategoryId,
    string CategoryCode,
    string Name,
    string AmountVnd);

public sealed record AopMonthlyDetailDto(
    int Month,
    string Note,
    List<AopMonthlyDetailRevenueDto> Revenues,
    List<AopMonthlyDetailExpenseDto> Expenses,
    List<AopDocumentDto> Documents,
    AopSummaryDto Totals);

public sealed record AopMonthlyDetailRevenueDto(
    string SourceCode,
    string Name,
    int SortOrder,
    string? AmountVnd,
    bool HasData);

public sealed record AopMonthlyDetailExpenseDto(
    ulong CategoryId,
    string CategoryCode,
    string Name,
    int SortOrder,
    string? AmountVnd,
    bool HasData);

#endregion

#region Download

public sealed record AopDocumentDownloadResult(
    Stream Stream,
    string ContentType,
    string FileName,
    bool CanPreview);

#endregion
