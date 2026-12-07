using Application.Common.Models;
using MediatR;

namespace Application.Handlers.SaasCategories.Commands.DeleteSaasCategory;

public class DeleteSaasCategoryCommand : IRequest<AppResponse>
{
    public ulong Id { get; set; }
}
