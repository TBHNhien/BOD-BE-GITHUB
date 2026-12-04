using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.CrmLeads.DTOs;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmLeads.Commands.ConvertCrmLeadToCustomer;

public class ConvertCrmLeadToCustomerCommand : IRequest<AppResponse<ConvertCrmLeadToCustomerResultDto>>
{
    [JsonIgnore]
    public ulong LeadId { get; set; }

    public string? CustomerName { get; set; }
    public string? TaxCode { get; set; }
    public string? Address { get; set; }
    public string? OpportunityName { get; set; }
    public CrmOpportunityType OpportunityType { get; set; } = CrmOpportunityType.NEW_BUSINESS;
    public decimal FinalValue { get; set; }
    public DateOnly? ClosedAt { get; set; }
    public ulong? PartnerId { get; set; }
    public ulong? ProjectId { get; set; }
    public ulong? OwnerUserId { get; set; }
    public string? Notes { get; set; }
}
