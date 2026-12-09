using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmOpportunities.Commands.UpdateCrmOpportunity;

public class UpdateCrmOpportunityCommandHandler(
    ICrmOpportunityRepository opportunityRepository,
    IPartnerRepository partnerRepository,
    IProjectRepository projectRepository,
    ISaasSubscriptionRepository saasSubscriptionRepository,
    IUserRepository userRepository
) : IRequestHandler<UpdateCrmOpportunityCommand, AppResponse>
{
    public async Task<AppResponse> Handle(UpdateCrmOpportunityCommand request, CancellationToken cancellationToken)
    {
        var opportunity = await opportunityRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == request.Id,
            cancellationToken: cancellationToken);

        if (opportunity == null)
            return AppResponse.Fail(MessageConstants.Crm.OpportunityNotFound, statusCode: HttpStatusCode.NotFound);

        if (!opportunity.Stage.IsOpen())
            return AppResponse.Fail(MessageConstants.Crm.OpportunityAlreadyClosed, statusCode: HttpStatusCode.Conflict);

        if (request.PartnerId.HasValue &&
            !await partnerRepository.AnyAsync(p => p.Id == request.PartnerId.Value, cancellationToken))
        {
            return AppResponse.Fail(MessageConstants.Crm.CustomerInvalid, statusCode: HttpStatusCode.BadRequest);
        }

        if (request.ProjectId.HasValue)
        {
            if (!await projectRepository.AnyAsync(p => p.Id == request.ProjectId.Value, cancellationToken))
                return AppResponse.Fail(MessageConstants.Project.NotFound, statusCode: HttpStatusCode.BadRequest);

            var projectAlreadyLinked = await opportunityRepository.AnyAsync(
                o => o.Id != opportunity.Id && o.ProjectId == request.ProjectId.Value,
                cancellationToken);
            if (projectAlreadyLinked)
                return AppResponse.Fail(MessageConstants.Crm.ProjectAlreadyLinked, statusCode: HttpStatusCode.Conflict);
        }

        if (request.SaasSubscriptionId.HasValue)
        {
            if (!await saasSubscriptionRepository.AnyAsync(s => s.Id == request.SaasSubscriptionId.Value, cancellationToken))
                return AppResponse.Fail(MessageConstants.Crm.SaasSubscriptionNotFound, statusCode: HttpStatusCode.BadRequest);

            var subAlreadyLinked = await opportunityRepository.AnyAsync(
                o => o.Id != opportunity.Id && o.SaasSubscriptionId == request.SaasSubscriptionId.Value,
                cancellationToken);
            if (subAlreadyLinked)
                return AppResponse.Fail(MessageConstants.Crm.SaasSubscriptionAlreadyLinked, statusCode: HttpStatusCode.Conflict);
        }

        if (request.OwnerUserId.HasValue &&
            !await userRepository.AnyAsync(u => u.Id == request.OwnerUserId.Value, cancellationToken))
        {
            return AppResponse.Fail(MessageConstants.User.NotFound, statusCode: HttpStatusCode.BadRequest);
        }

        opportunity.Name = request.Name;
        opportunity.PartnerId = request.PartnerId;
        opportunity.NeedDescription = CrmLeadNeedTypeExtensions.Normalize(request.NeedDescription);
        opportunity.OpportunityType = request.OpportunityType;
        opportunity.ExpectedValue = request.ExpectedValue;
        opportunity.Probability = request.Probability;
        opportunity.ExpectedCloseDate = request.ExpectedCloseDate;
        opportunity.ProjectId = request.ProjectId;
        opportunity.SaasSubscriptionId = request.SaasSubscriptionId;
        opportunity.OwnerUserId = request.OwnerUserId;
        opportunity.Notes = request.Notes;

        opportunityRepository.Update(opportunity);
        await opportunityRepository.SaveChangesAsync(cancellationToken);

        return AppResponse.Success(MessageConstants.MessageResponse.Success);
    }
}
