using System.Net;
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
    IUserRepository userRepository
) : IRequestHandler<UpdateCrmOpportunityCommand, AppResponse>
{
    public async Task<AppResponse> Handle(UpdateCrmOpportunityCommand request, CancellationToken cancellationToken)
    {
        var opportunity = await opportunityRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == request.Id,
            cancellationToken: cancellationToken);

        if (opportunity == null)
            return AppResponse.Fail("Không tìm thấy Opportunity.", statusCode: HttpStatusCode.NotFound);

        if (!opportunity.Stage.IsOpen())
            return AppResponse.Fail("Opportunity đã đóng (Won/Lost), không thể chỉnh sửa.", statusCode: HttpStatusCode.Conflict);

        if (request.PartnerId.HasValue &&
            !await partnerRepository.AnyAsync(p => p.Id == request.PartnerId.Value, cancellationToken))
        {
            return AppResponse.Fail("PartnerId không tồn tại.", statusCode: HttpStatusCode.BadRequest);
        }

        if (request.ProjectId.HasValue)
        {
            if (!await projectRepository.AnyAsync(p => p.Id == request.ProjectId.Value, cancellationToken))
                return AppResponse.Fail("ProjectId không tồn tại.", statusCode: HttpStatusCode.BadRequest);

            var projectAlreadyLinked = await opportunityRepository.AnyAsync(
                o => o.Id != opportunity.Id && o.ProjectId == request.ProjectId.Value,
                cancellationToken);
            if (projectAlreadyLinked)
                return AppResponse.Fail("Project này đã được gắn với một Opportunity khác.", statusCode: HttpStatusCode.Conflict);
        }

        if (request.OwnerUserId.HasValue &&
            !await userRepository.AnyAsync(u => u.Id == request.OwnerUserId.Value, cancellationToken))
        {
            return AppResponse.Fail("OwnerUserId không tồn tại.", statusCode: HttpStatusCode.BadRequest);
        }

        opportunity.Name = request.Name;
        opportunity.PartnerId = request.PartnerId;
        opportunity.OpportunityType = request.OpportunityType;
        opportunity.ExpectedValue = request.ExpectedValue;
        opportunity.Probability = request.Probability;
        opportunity.ExpectedCloseDate = request.ExpectedCloseDate;
        opportunity.ProjectId = request.ProjectId;
        opportunity.OwnerUserId = request.OwnerUserId;
        opportunity.Notes = request.Notes;

        opportunityRepository.Update(opportunity);
        await opportunityRepository.SaveChangesAsync(cancellationToken);

        return AppResponse.Success("Cập nhật Opportunity thành công.");
    }
}
