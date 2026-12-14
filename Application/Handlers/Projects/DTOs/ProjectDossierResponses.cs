namespace Application.Handlers.Projects.DTOs;

public record ProjectDossierMutationResponse(ulong Id, long ProjectRevision, string Status, object? Details = null);
public record ProjectDocumentFileResponse(ulong FileAttachmentId, string FileName, long Size, string? ContentType, string DownloadUrl);

public record ProjectDocumentResponse(ulong Id, ulong ProjectId, Domain.Entities.Business.ProjectDocumentType Type,
    string DisplayName, string? DocumentStatus, DateOnly? DocumentDate, string? Notes, ulong? PhaseId, ProjectDocumentFileResponse File, bool AllowAiRead = true);
public record ProjectARResponse(decimal? Amount, string Currency, DateOnly? ReportDate, DateTime? RecordedAt)
{
    public string Source { get; init; } = "PHASE_ROLLUP";
    public int KnownPhaseCount { get; init; }
    public int ExpectedPhaseCount { get; init; }
    public bool IsComplete => ExpectedPhaseCount > 0 && KnownPhaseCount == ExpectedPhaseCount;
}

public record ProjectCashCollectionResponse(string Currency, string AmountBasis, decimal? ContractCollectibleTotal,
    decimal? ReceivedAmountCumulative, decimal? RemainingContractAmount, decimal? OverCollectedAmount,
    decimal? CollectionPercent, bool CanRenderDonut, decimal? CollectedSlice, decimal? RemainingSlice);
