namespace Application.Handlers.Projects.DTOs;

public record ProjectPhaseValueWarning(string Code, string Message);
public record ProjectPhaseContractValueCheckResponse(ulong ProjectId, long ProjectRevision, string Currency,
    decimal? ProjectContractValue, decimal? TotalPhaseContractValue, decimal KnownPhaseContractValue,
    int MissingPhaseValueCount, bool? IsExceeded, decimal? ExceededAmount, List<ProjectPhaseValueWarning> Warnings);
