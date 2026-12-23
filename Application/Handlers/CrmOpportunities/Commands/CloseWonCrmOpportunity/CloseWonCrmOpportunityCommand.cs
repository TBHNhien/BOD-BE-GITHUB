using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.CrmOpportunities.DTOs;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmOpportunities.Commands.CloseWonCrmOpportunity;

public class CloseWonCrmOpportunityCommand : IRequest<AppResponse<CloseWonCrmOpportunityResultDto>>
{
    [JsonIgnore] public ulong Id { get; set; }
    public decimal? FinalValue { get; set; }
    public DateOnly? ClosedAt { get; set; }

    // Project / Digital Transformation fields
    public ulong? ProjectId { get; set; }
    public string? ProjectName { get; set => field = TrimOptional(value); }
    public string? ProjectDescription { get; set => field = TrimOptional(value); }
    public DateOnly? ProjectStartDate { get; set; }
    public ulong? ManagerUserId { get; set; }
    public ulong? ProvinceId { get; set; }

    // SaaS fields
    public ulong? SaasSubscriptionId { get; set; }
    public ulong? ProductId { get; set; }
    public ulong? SaasCategoryId { get; set; }
    public SaasBillingCycle? BillingCycle { get; set; }
    public decimal? Mrr { get; set; }
    public int? AccountCount { get; set; }
    public DateOnly? SaasStartDate { get; set; }
    public DateOnly? SaasEndDate { get; set; }
    public SaasSubscriptionStatus? SaasStatus { get; set; }

    /// <summary>Confirmed implementation/integration cost for MebiOS/SaaS opportunity.</summary>
    public decimal? Cost
    {
        get;
        set
        {
            field = value;
            CostSpecified = true;
        }
    }

    [JsonIgnore] public bool CostSpecified { get; private set; }

    public string? CostNote
    {
        get;
        set
        {
            field = TrimOptional(value);
            CostNoteSpecified = true;
        }
    }

    [JsonIgnore] public bool CostNoteSpecified { get; private set; }

    /// <summary>One-off sales commission in VND for a MebiOS/SaaS deal, saved on its subscription and booked at the start date.</summary>
    public decimal? CommissionAmount
    {
        get;
        set
        {
            field = value;
            CommissionAmountSpecified = true;
        }
    }

    [JsonIgnore] public bool CommissionAmountSpecified { get; private set; }

    // Customer & common fields
    public string? CustomerName { get; set => field = TrimOptional(value); }
    public string? TaxCode { get; set => field = TrimOptional(value); }
    public string? Notes { get; set => field = TrimOptional(value); }

    private static string? TrimOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
