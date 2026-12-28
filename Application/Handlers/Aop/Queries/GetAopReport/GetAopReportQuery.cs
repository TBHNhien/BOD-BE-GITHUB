using Application.Common.Models;
using Application.Handlers.Aop.DTOs;
using MediatR;

namespace Application.Handlers.Aop.Queries.GetAopReport;

public sealed record GetAopReportQuery(int Year, string Period, int? Month)
    : IRequest<AppResponse<AopReportResponse>>;
