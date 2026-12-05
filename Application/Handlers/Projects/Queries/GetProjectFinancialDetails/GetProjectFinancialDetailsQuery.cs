using Application.Common.Models;
using MediatR;
namespace Application.Handlers.Projects.Queries.GetProjectFinancialDetails;

public class GetProjectFinancialDetailsQuery : IRequest<AppResponse<object>> { public ulong ProjectId { get; set; } public DateOnly? AsOfDate { get; set; } }
