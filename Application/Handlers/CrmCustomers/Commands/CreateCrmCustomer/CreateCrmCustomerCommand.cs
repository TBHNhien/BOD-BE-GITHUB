using Application.Common.Models;
using Application.Handlers.CrmAnalytics.DTOs;
using MediatR;

namespace Application.Handlers.CrmCustomers.Commands.CreateCrmCustomer;

public class CreateCrmCustomerCommand : IRequest<AppResponse<CrmCustomerCreatedResponse>>
{
    public string Code { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? PartnerType { get; set; }
    public string? TaxCode { get; set; }
    public string? ContactName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? Notes { get; set; }
    public string? Status { get; set; }
    public bool IsDigitalTransformation { get; set; }
    public ulong? ProvinceId { get; set; }
    public DateOnly? OnboardedDate { get; set; }
    public ulong? IndustryId { get; set; }
    public List<ulong>? IndustryIds { get; set; }
    public ulong? OwnerUserId { get; set; }
}
