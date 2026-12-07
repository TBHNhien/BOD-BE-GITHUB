using System.Text.Json.Serialization;
using Application.Common.Models;
using MediatR;

namespace Application.Handlers.CrmCustomers.Commands.UpdateCrmCustomerCode;

public class UpdateCrmCustomerCodeCommand : IRequest<AppResponse>
{
    [JsonIgnore]
    public ulong Id { get; set; }

    public string Code { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
}
