using System.Net;
using Application.Common.Models;
using Application.Interfaces.Repositories.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmOpportunities.Commands.DeleteCrmOpportunity;

public class DeleteCrmOpportunityCommandHandler(ICrmOpportunityRepository opportunityRepository)
    : IRequestHandler<DeleteCrmOpportunityCommand, AppResponse>
{
    public async Task<AppResponse> Handle(DeleteCrmOpportunityCommand request, CancellationToken cancellationToken)
    {
        var opportunity = await opportunityRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == request.Id,
            cancellationToken: cancellationToken);

        if (opportunity == null)
            return AppResponse.Fail("Không tìm thấy Opportunity.", statusCode: HttpStatusCode.NotFound);

        if (opportunity.Stage == CrmPipelineStage.CLOSED_WON)
            return AppResponse.Fail("Không thể xóa Opportunity đã chốt thắng (CLOSED_WON).", statusCode: HttpStatusCode.Conflict);

        opportunityRepository.Remove(opportunity);
        await opportunityRepository.SaveChangesAsync(cancellationToken);

        return AppResponse.Success("Xóa Opportunity thành công.");
    }
}
