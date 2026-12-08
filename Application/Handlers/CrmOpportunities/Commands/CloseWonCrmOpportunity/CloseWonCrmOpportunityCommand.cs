using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.CrmOpportunities.DTOs;
using MediatR;

namespace Application.Handlers.CrmOpportunities.Commands.CloseWonCrmOpportunity;

public class CloseWonCrmOpportunityCommand : IRequest<AppResponse<CloseWonCrmOpportunityResultDto>>
{
    [JsonIgnore] public ulong Id { get; set; }
    public decimal? FinalValue { get; set; }
    public DateOnly? ClosedAt { get; set; }
    public ulong? ProjectId { get; set; }
    public string? ProjectName { get; set => field = TrimOptional(value); }
    public string? ProjectDescription { get; set => field = TrimOptional(value); }
    public DateOnly? ProjectStartDate { get; set; }
    public ulong? ManagerUserId { get; set; }
    public string? CustomerName { get; set => field = TrimOptional(value); }
    public string? TaxCode { get; set => field = TrimOptional(value); }
    public string? Notes { get; set => field = TrimOptional(value); }

    private static string? TrimOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
