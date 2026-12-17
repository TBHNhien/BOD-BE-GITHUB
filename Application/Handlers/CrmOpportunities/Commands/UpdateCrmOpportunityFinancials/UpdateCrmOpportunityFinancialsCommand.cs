using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.CrmOpportunities.DTOs;
using MediatR;

namespace Application.Handlers.CrmOpportunities.Commands.UpdateCrmOpportunityFinancials;

public class UpdateCrmOpportunityFinancialsCommand : IRequest<AppResponse<CrmOpportunityDetailResponse>>
{
    [JsonIgnore] public ulong Id { get; set; }

    public decimal? FinalValue
    {
        get;
        set
        {
            field = value;
            FinalValueSpecified = true;
        }
    }

    [JsonIgnore] public bool FinalValueSpecified { get; private set; }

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
            field = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            CostNoteSpecified = true;
        }
    }

    [JsonIgnore] public bool CostNoteSpecified { get; private set; }

    public DateOnly? ClosedAt
    {
        get;
        set
        {
            field = value;
            ClosedAtSpecified = true;
        }
    }

    [JsonIgnore] public bool ClosedAtSpecified { get; private set; }
}
