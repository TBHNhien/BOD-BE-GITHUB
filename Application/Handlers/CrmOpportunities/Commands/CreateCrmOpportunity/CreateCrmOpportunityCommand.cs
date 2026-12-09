using Application.Common.Models;
using Application.Handlers.CrmOpportunities.DTOs;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmOpportunities.Commands.CreateCrmOpportunity;

public class CreateCrmOpportunityCommand : IRequest<AppResponse<CrmOpportunityCreatedResponse>>
{
    public string Name { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public ulong? LeadId { get; set; }
    public ulong? PartnerId { get; set; }
    public string? NeedDescription { get; set => field = TrimOptional(value); }
    public CrmOpportunityType OpportunityType { get; set; } = CrmOpportunityType.NEW_BUSINESS;
    public CrmPipelineStage Stage { get; set; } = CrmPipelineStage.DISCOVERY;
    public decimal ExpectedValue { get; set; }
    public int? Probability { get; set; }
    public DateOnly? ExpectedCloseDate { get; set; }
    public ulong? OwnerUserId { get; set; }
    public string? Notes { get; set => field = TrimOptional(value); }

    private static string? TrimOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
