using Application.Common.Models;
using Application.Handlers.Aop.DTOs;
using MediatR;

namespace Application.Handlers.Aop.Queries.GetAopPlan;

public sealed record GetAopPlanQuery(int Year) : IRequest<AppResponse<AopPlanResponse>>;
