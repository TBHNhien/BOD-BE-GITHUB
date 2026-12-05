using Application.Common.Models;
using Application.Handlers.PaymentMilestones.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Mapster;
using MediatR;

namespace Application.Handlers.PaymentMilestones.Commands.CreatePaymentMilestone;

public class CreatePaymentMilestoneCommandHandler(
    IPaymentMilestoneRepository repository, IProjectRepository projectRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<CreatePaymentMilestoneCommand, AppResponse<PaymentMilestoneResponse>>
{
    public Task<AppResponse<PaymentMilestoneResponse>> Handle(
        CreatePaymentMilestoneCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            if (request.ProjectId is { } projectId && !await projectRepository.AnyAsync(x => x.Id == projectId, ct))
                return AppResponse<PaymentMilestoneResponse>.Fail("Project does not exist.");

            var milestone = new PaymentMilestone { DueDate = request.DueDate };
            request.ApplyTo(milestone);
            repository.Add(milestone);
            await repository.SaveChangesAsync(ct);
            return AppResponse<PaymentMilestoneResponse>.Success(milestone.Adapt<PaymentMilestoneResponse>());
        }, cancellationToken: cancellationToken);
}
