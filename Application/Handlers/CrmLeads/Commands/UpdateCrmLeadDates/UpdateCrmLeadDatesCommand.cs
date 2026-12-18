using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.CrmLeads.DTOs;
using MediatR;

namespace Application.Handlers.CrmLeads.Commands.UpdateCrmLeadDates;

public class UpdateCrmLeadDatesCommand : IRequest<AppResponse<CrmLeadDetailResponse>>
{
    [JsonIgnore] public ulong Id { get; set; }

    /// <summary>Lead creation timestamp (used for CRM funnel & monthly trend reporting).</summary>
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

    /// <summary>Lead conversion timestamp (only valid when status is CONVERTED).</summary>
    public DateTime? ConvertedAt
    {
        get;
        set
        {
            field = value;
            ConvertedAtSpecified = true;
        }
    }

    [JsonIgnore] public bool ConvertedAtSpecified { get; private set; }
}
