using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.CrmOpportunities.DTOs;
using MediatR;

namespace Application.Handlers.CrmOpportunities.Commands.UpdateCrmOpportunityDates;

public class UpdateCrmOpportunityDatesCommand : IRequest<AppResponse<CrmOpportunityDetailResponse>>
{
    [JsonIgnore] public ulong Id { get; set; }

    /// <summary>Opportunity creation / Lead-to-Opportunity conversion timestamp.</summary>
    public DateTime? CreatedAt
    {
        get;
        set
        {
            field = value;
            CreatedAtSpecified = true;
        }
    }

    [JsonIgnore] public bool CreatedAtSpecified { get; private set; }

    /// <summary>Expected close date (nullable to clear).</summary>
    public DateOnly? ExpectedCloseDate
    {
        get;
        set
        {
            field = value;
            ExpectedCloseDateSpecified = true;
        }
    }

    [JsonIgnore] public bool ExpectedCloseDateSpecified { get; private set; }

    /// <summary>Closed date for CLOSED_WON or CLOSED_LOST opportunities.</summary>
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
