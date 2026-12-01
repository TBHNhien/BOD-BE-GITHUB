using System.Net;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmOpportunities.Commands.UpdateCrmOpportunityStage;

public class UpdateCrmOpportunityStageCommandHandler(
    ICrmOpportunityRepository opportunityRepository,
    ICrmOpportunityStageHistoryRepository stageHistoryRepository,
    ICurrentUserService currentUserService,
    IDateTimeService dateTimeService,
    IUnitOfWork unitOfWork
) : IRequestHandler<UpdateCrmOpportunityStageCommand, AppResponse>
{
    public async Task<AppResponse> Handle(UpdateCrmOpportunityStageCommand request, CancellationToken cancellationToken)
    {
        if (!request.Stage.IsOpen())
        {
            return AppResponse.Fail(
                "Để chốt thắng hoặc đóng thất bại, hãy sử dụng endpoint /close-won hoặc /close-lost.",
                statusCode: HttpStatusCode.BadRequest);
        }

        var opportunity = await opportunityRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == request.Id,
            cancellationToken: cancellationToken);

        if (opportunity == null)
            return AppResponse.Fail("Không tìm thấy Opportunity.", statusCode: HttpStatusCode.NotFound);

        if (!opportunity.Stage.IsOpen())
            return AppResponse.Fail("Opportunity đã đóng, không thể đổi giai đoạn Pipeline.", statusCode: HttpStatusCode.Conflict);

        await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var fromStage = opportunity.Stage;
            var toStage = request.Stage;

            opportunity.Stage = toStage;
            opportunity.Probability = request.Probability ?? toStage.GetDefaultProbability();
            if (request.ExpectedValue.HasValue)
                opportunity.ExpectedValue = request.ExpectedValue.Value;

            opportunityRepository.Update(opportunity);

            stageHistoryRepository.Add(new CrmOpportunityStageHistory
            {
                OpportunityId = opportunity.Id,
                FromStage = fromStage,
                ToStage = toStage,
                ExpectedValue = opportunity.ExpectedValue,
                Probability = opportunity.Probability,
                ChangedByUserId = currentUserService.UserId,
                ChangedAt = dateTimeService.UtcNow,
                Notes = request.Notes
            });

            await opportunityRepository.SaveChangesAsync(ct);
        }, cancellationToken: cancellationToken);

        return AppResponse.Success("Cập nhật giai đoạn Pipeline thành công.");
    }
}
