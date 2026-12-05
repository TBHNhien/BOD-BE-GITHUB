using Application.Common.Models;
using MediatR;

namespace Application.Handlers.Partners.Commands.DeletePartner;

public class DeletePartnerCommand : IRequest<AppResponse>
{
    public ulong Id { get; set; }
}
