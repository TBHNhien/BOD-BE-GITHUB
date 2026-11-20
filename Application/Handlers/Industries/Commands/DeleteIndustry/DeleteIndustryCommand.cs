using Application.Common.Models;
using MediatR;

namespace Application.Handlers.Industries.Commands.DeleteIndustry;

public class DeleteIndustryCommand : IRequest<AppResponse>
{
    public ulong Id { get; set; }
}
