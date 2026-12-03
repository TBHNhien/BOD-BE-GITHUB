using Application.Common.Models;
using Application.Handlers.PaymentMilestones.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.PaymentMilestones.Queries.GetPaymentMilestones;

public class GetPaymentMilestonesQueryHandler(IPaymentMilestoneRepository repository)
    : IRequestHandler<GetPaymentMilestonesQuery, AppResponse<List<PaymentMilestoneResponse>>>
{
    public async Task<AppResponse<List<PaymentMilestoneResponse>>> Handle(
        GetPaymentMilestonesQuery request, CancellationToken cancellationToken)
    {
        var milestones = await repository.GetAllAsync<PaymentMilestoneResponse>(
            predicate: x => (!request.From.HasValue || x.DueDate >= request.From.Value) &&
                            (!request.To.HasValue || x.DueDate <= request.To.Value) &&
                            (!request.Status.HasValue || x.Status == request.Status.Value) &&
                            (!request.ProjectId.HasValue || x.ProjectId == request.ProjectId.Value),
            orderBy: q => q.OrderBy(x => x.DueDate).ThenBy(x => x.Id),
            asNoTracking: true, cancellationToken: cancellationToken);
        return AppResponse<List<PaymentMilestoneResponse>>.Success(milestones);
    }
}
