namespace Application.Handlers.Projects.DTOs;

public record ProjectStatusCountsResponse(int Planned, int InProgress, int OnHold, int Accepted, int Cancelled);
