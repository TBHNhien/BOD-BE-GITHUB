using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.CrmOpportunities.DTOs;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmOpportunities.Commands.UpdateCrmOpportunityStage;

public class UpdateCrmOpportunityStageCommand : IRequest<AppResponse<UpdateCrmOpportunityStageResultDto>>
{
    [JsonIgnore] public ulong Id { get; set; }
    public CrmPipelineStage Stage { get; set; }
    public int? Probability { get; set; }
    public decimal? ExpectedValue { get; set; }
    public DateOnly? ClosedAt { get; set; }
    public ulong? ProjectId { get; set; }
    public string? ProjectName { get; set => field = TrimOptional(value); }
    public string? ProjectDescription { get; set => field = TrimOptional(value); }
    public DateOnly? ProjectStartDate { get; set; }
    public ulong? ManagerUserId { get; set; }
    public ulong? ProvinceId { get; set; }
    public ulong? SaasSubscriptionId { get; set; }
    public ulong? ProductId { get; set; }
    public ulong? SaasCategoryId { get; set; }
    public SaasBillingCycle? BillingCycle { get; set; }
    public decimal? Mrr { get; set; }
    public DateOnly? SaasStartDate { get; set; }
    public DateOnly? SaasEndDate { get; set; }
    public SaasSubscriptionStatus? SaasStatus { get; set; }
    public string? CustomerName { get; set => field = TrimOptional(value); }
    public string? TaxCode { get; set => field = TrimOptional(value); }
    public string? LostReason { get; set => field = TrimOptional(value); }
    public string? Notes { get; set => field = TrimOptional(value); }

    private static string? TrimOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
