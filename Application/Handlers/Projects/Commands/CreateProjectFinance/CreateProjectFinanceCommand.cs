using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Commands.CreateProjectFinance;

public class CreateProjectFinanceCommand : ProjectFinanceRequest, IRequest<AppResponse<ProjectFinanceResponse>>
{
    [JsonIgnore]
    public ulong Id { get; set; }
}
