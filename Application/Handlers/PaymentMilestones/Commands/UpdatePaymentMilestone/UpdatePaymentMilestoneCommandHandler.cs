using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.PaymentMilestones.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Mapster;
using MediatR;

namespace Application.Handlers.PaymentMilestones.Commands.UpdatePaymentMilestone;

public class UpdatePaymentMilestoneCommandHandler(
    IPaymentMilestoneRepository repository, IProjectRepository projectRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdatePaymentMilestoneCommand, AppResponse<PaymentMilestoneResponse>>
{
    public Task<AppResponse<PaymentMilestoneResponse>> Handle(
        UpdatePaymentMilestoneCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var milestone = await repository.GetForUpdateAsync(request.Id, ct);
            if (milestone == null)
                return AppResponse<PaymentMilestoneResponse>.Fail(
                    MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

            // A milestone may keep the link to a project that was deleted after it was entered.
            if (request.ProjectId is { } projectId && projectId != milestone.ProjectId &&
                !await projectRepository.AnyAsync(x => x.Id == projectId, ct))
                return AppResponse<PaymentMilestoneResponse>.Fail("Project does not exist.");

            request.ApplyTo(milestone);
            await repository.SaveChangesAsync(ct);
            return AppResponse<PaymentMilestoneResponse>.Success(milestone.Adapt<PaymentMilestoneResponse>());
        }, cancellationToken: cancellationToken);
}
