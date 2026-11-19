using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Commands.CreateProject;

public class CreateProjectCommand : ProjectWriteRequest, IRequest<AppResponse>
{
    public ProjectFinanceRequest? InitialFinance { get; set; }
}
