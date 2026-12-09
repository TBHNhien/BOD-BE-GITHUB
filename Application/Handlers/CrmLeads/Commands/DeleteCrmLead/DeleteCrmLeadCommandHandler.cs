using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmLeads.Commands.DeleteCrmLead;

public class DeleteCrmLeadCommandHandler(
    ICrmLeadRepository leadRepository,
    IPartnerRepository partnerRepository,
    ICrmOpportunityRepository opportunityRepository,
    IProjectRepository projectRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteCrmLeadCommand, AppResponse>
{
    public async Task<AppResponse> Handle(DeleteCrmLeadCommand request, CancellationToken cancellationToken)
    {
        var lead = await leadRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == request.Id,
            cancellationToken: cancellationToken);

        if (lead == null)
            return AppResponse.Fail(MessageConstants.Crm.LeadNotFound, statusCode: HttpStatusCode.NotFound);

        if (lead.Status == CrmLeadStatus.CONVERTED)
            return AppResponse.Fail(MessageConstants.Crm.LeadAlreadyConverted, statusCode: HttpStatusCode.Conflict);

        return await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var partnerId = lead.PartnerId;
            leadRepository.Remove(lead);

            if (partnerId.HasValue)
            {
                var partner = await partnerRepository.FirstOrDefaultAsync(
                    predicate: p => p.Id == partnerId.Value,
                    cancellationToken: ct);

                if (partner != null && string.Equals(partner.Status, "DRAFT", StringComparison.OrdinalIgnoreCase))
                {
                    var usedElsewhere =
                        await leadRepository.AnyAsync(x => x.Id != lead.Id && x.PartnerId == partner.Id, ct) ||
                        await opportunityRepository.AnyAsync(o => o.PartnerId == partner.Id, ct) ||
                        await projectRepository.AnyAsync(p => p.CustomerPartnerId == partner.Id, ct);

                    if (!usedElsewhere)
                        partnerRepository.Remove(partner);
                }
            }

            await leadRepository.SaveChangesAsync(ct);
            return AppResponse.Success(MessageConstants.MessageResponse.Success);
        }, cancellationToken: cancellationToken);
    }
}
