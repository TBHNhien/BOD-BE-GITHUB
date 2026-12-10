using System.Net;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmOpportunities.Commands.DeleteCrmOpportunity;

public class DeleteCrmOpportunityCommandHandler(
    ICrmOpportunityRepository opportunityRepository,
    ICrmLeadRepository leadRepository,
    IUnitOfWork unitOfWork)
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

        return await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var leadId = opportunity.LeadId;
            opportunityRepository.Remove(opportunity);

            if (leadId.HasValue)
            {
                var lead = await leadRepository.FirstOrDefaultAsync(
                    predicate: x => x.Id == leadId.Value,
                    cancellationToken: ct);

                if (lead != null && lead.Status == CrmLeadStatus.CONVERTED)
                {
                    var hasOtherOpportunities = await opportunityRepository.AnyAsync(
                        o => o.LeadId == lead.Id && o.Id != opportunity.Id,
                        ct);

                    if (!hasOtherOpportunities)
                    {
                        lead.Status = CrmLeadStatus.QUALIFIED;
                        leadRepository.Update(lead);
                    }
                }
            }

            await opportunityRepository.SaveChangesAsync(ct);

            return AppResponse.Success("Xóa Opportunity thành công.");
        }, cancellationToken: cancellationToken);
    }
}
