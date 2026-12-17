using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using MediatR;

namespace Application.Handlers.Products.Commands.UpdateProduct;

public class UpdateProductCommand : IRequest<AppResponse>
{
    [JsonIgnore]
    public ulong Id { get; set; }

    public string? Code { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
    public string Name { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string? Description { get; set => field = value?.Trim(); }
    public string Status { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string? PricingModel { get; set => field = value?.Trim(); }
    public ulong? OwnerUserId { get; set; }
    public ulong[]? IndustryIds
    {
        get;
        set
        {
            field = value;
            IndustryIdsSpecified = true;
        }
    }

    [JsonIgnore]
    public bool IndustryIdsSpecified { get; private set; }

    public ProductPartnerLinkRequest[]? Partners
    {
        get;
        set
        {
            field = value;
            PartnersSpecified = true;
        }
    }

    [JsonIgnore]
    public bool PartnersSpecified { get; private set; }

    public string? DemoUrl { get; set => field = value?.Trim(); }

    public decimal? InitialCost
    {
        get;
        set
        {
            field = value;
            InitialCostSpecified = true;
        }
    }

    [JsonIgnore]
    public bool InitialCostSpecified { get; private set; }

    public DateOnly? InitialCostDate
    {
        get;
        set
        {
            field = value;
            InitialCostDateSpecified = true;
        }
    }

    [JsonIgnore]
    public bool InitialCostDateSpecified { get; private set; }

    public string? InitialCostNote
    {
        get;
        set
        {
            field = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            InitialCostNoteSpecified = true;
        }
    }

    [JsonIgnore]
    public bool InitialCostNoteSpecified { get; private set; }
}
