using System.Text.Json.Serialization;
using Application.Common.Models;
using MediatR;

namespace Application.Handlers.CrmCustomers.Commands.UpdateCrmCustomer;

public class UpdateCrmCustomerCommand : IRequest<AppResponse>
{
    [JsonIgnore]
    public ulong Id { get; set; }

    public string? Code { get; set => field = value?.Trim(); }
    public string Name { get; set; } = string.Empty;
    public string? PartnerType { get; set; }
    public string? TaxCode { get; set; }
    public string? RepresentativeName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? Notes { get; set; }
    public string Status { get; set; } = "ACTIVE";
    public bool IsDigitalTransformation { get; set; }
    public ulong? ProvinceId { get; set; }
    public DateOnly? OnboardedDate { get; set; }
    public ulong? IndustryId { get; set; }
    public List<ulong>? IndustryIds { get; set; }
    public ulong? OwnerUserId { get; set; }
}
