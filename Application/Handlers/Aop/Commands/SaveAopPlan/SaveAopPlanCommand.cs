using Application.Common.Models;
using Application.Handlers.Aop.DTOs;
using MediatR;

namespace Application.Handlers.Aop.Commands.SaveAopPlan;

public sealed class SaveAopPlanCommand : IRequest<AppResponse<AopPlanResponse>>
{
    public int Year { get; set; }
    public SaveAopPlanPayload Payload { get; set; } = null!;
}
