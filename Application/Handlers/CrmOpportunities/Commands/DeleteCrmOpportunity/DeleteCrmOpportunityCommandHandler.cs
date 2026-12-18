using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmOpportunities.Commands.DeleteCrmOpportunity;

public class DeleteCrmOpportunityCommandHandler(
    ICrmOpportunityRepository opportunityRepository,
    ICrmLeadRepository leadRepository,
    IProjectRepository projectRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteCrmOpportunityCommand, AppResponse>
{
    public async Task<AppResponse> Handle(DeleteCrmOpportunityCommand request, CancellationToken cancellationToken)
    {
        var opportunity = await opportunityRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == request.Id,
            cancellationToken: cancellationToken);

        if (opportunity == null)
            return AppResponse.Fail(MessageConstants.Crm.OpportunityNotFound, statusCode: HttpStatusCode.NotFound);

        if (opportunity.Stage == CrmPipelineStage.CLOSED_WON && opportunity.ProjectId.HasValue)
        {
            var hasActiveProject = await projectRepository.AnyAsync(
                p => p.Id == opportunity.ProjectId.Value,
                cancellationToken);

            if (hasActiveProject)
            {
                return AppResponse.Fail(
                    MessageConstants.Crm.OpportunityLinkedProjectCannotDelete,
                    statusCode: HttpStatusCode.Conflict);
            }
        }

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
                        lead.ConvertedAt = null;
                        leadRepository.Update(lead);
                    }
                }
            }

            await opportunityRepository.SaveChangesAsync(ct);

            return AppResponse.Success(MessageConstants.MessageResponse.Success);
        }, cancellationToken: cancellationToken);
    }
}
