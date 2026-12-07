namespace Application.Handlers.Projects.DTOs;

public record ProjectPhaseCashMonthResponse(string Month, decimal? ReceivedAmount, decimal? PaidAmount,
    DateTime RecordedAt);
