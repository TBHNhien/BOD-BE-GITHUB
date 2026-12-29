using System.Net;
using Application.Common.Constants;
using Application.Common.Helpers;
using Application.Common.Localization;
using Application.Common.Models;
using Application.Handlers.CrmOpportunities.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmOpportunities.Commands.CreateCrmOpportunity;

public class CreateCrmOpportunityCommandHandler(
    ICrmOpportunityRepository opportunityRepository,
    ICrmOpportunityStageHistoryRepository stageHistoryRepository,
    ICrmLeadRepository leadRepository,
    IPartnerRepository partnerRepository,
    IUserRepository userRepository,
    ICurrentUserService currentUserService,
    IDateTimeService dateTimeService,
    IUnitOfWork unitOfWork
) : IRequestHandler<CreateCrmOpportunityCommand, AppResponse<CrmOpportunityCreatedResponse>>
{
    public async Task<AppResponse<CrmOpportunityCreatedResponse>> Handle(
        CreateCrmOpportunityCommand request,
        CancellationToken cancellationToken)
    {
        if (!request.Stage.IsActiveOpen())
        {
            return AppResponse<CrmOpportunityCreatedResponse>.Fail(
                MessageConstants.Crm.OpportunityMustStartOpen,
                statusCode: HttpStatusCode.BadRequest);
        }

        CrmLead? lead = null;
        if (request.LeadId.HasValue)
        {
            lead = await leadRepository.FirstOrDefaultAsync(
                predicate: l => l.Id == request.LeadId.Value,
                asNoTracking: true,
                cancellationToken: cancellationToken);
            if (lead == null)
                return AppResponse<CrmOpportunityCreatedResponse>.Fail(MessageConstants.Crm.LeadNotFound, statusCode: HttpStatusCode.BadRequest);
        }

        var partnerId = request.PartnerId ?? lead?.PartnerId;
        if (!partnerId.HasValue || partnerId.Value == 0)
            return AppResponse<CrmOpportunityCreatedResponse>.Fail(MessageConstants.Crm.CustomerRequired, statusCode: HttpStatusCode.BadRequest);

        if (!await partnerRepository.AnyAsync(p => p.Id == partnerId.Value && p.IsCustomer, cancellationToken))
            return AppResponse<CrmOpportunityCreatedResponse>.Fail(MessageConstants.Crm.CustomerInvalid, statusCode: HttpStatusCode.BadRequest);

        var ownerUserId = request.OwnerUserId ?? lead?.OwnerUserId ?? currentUserService.UserId;
        if (ownerUserId.HasValue &&
            !await userRepository.AnyAsync(u => u.Id == ownerUserId.Value, cancellationToken))
        {
            return AppResponse<CrmOpportunityCreatedResponse>.Fail(MessageConstants.User.NotFound, statusCode: HttpStatusCode.BadRequest);
        }

        var normalizedNeed = CrmLeadNeedTypeExtensions.Normalize(request.NeedDescription ?? lead?.NeedDescription);
        var probability = request.Probability ?? request.Stage.GetDefaultProbability();

        return await unitOfWork.ExecuteWithCodeRetryAsync<CrmOpportunity, AppResponse<CrmOpportunityCreatedResponse>>(async ct =>
        {
            var code = await EntityCodeGenerator.GenerateAsync(
                "OP-" + request.Name,
                "OPTY",
                opportunityRepository.CodeExistsAsync,
                ct);

            if (code == null)
            {
                return AppResponse<CrmOpportunityCreatedResponse>.Fail(
                    MessageConstants.Crm.OpportunityCodeConflict,
                    statusCode: HttpStatusCode.Conflict);
            }

            var opportunity = new CrmOpportunity
            {
                Code = code,
                Name = request.Name,
                LeadId = request.LeadId,
                PartnerId = partnerId.Value,
                NeedDescription = normalizedNeed,
                OpportunityType = request.OpportunityType,
                Stage = request.Stage,
                ExpectedValue = request.ExpectedValue,
                Probability = probability,
                ExpectedCloseDate = request.ExpectedCloseDate,
                OwnerUserId = ownerUserId,
                Notes = request.Notes
            };

            opportunityRepository.Add(opportunity);
            await opportunityRepository.SaveChangesAsync(ct);

            stageHistoryRepository.Add(new CrmOpportunityStageHistory
            {
                OpportunityId = opportunity.Id,
                FromStage = null,
                ToStage = opportunity.Stage,
                ExpectedValue = opportunity.ExpectedValue,
                Probability = opportunity.Probability,
                ChangedByUserId = currentUserService.UserId,
                ChangedAt = dateTimeService.UtcNow,
                Notes = L.Get("Crm_CreateOpportunityInitialNote")
            });

            await opportunityRepository.SaveChangesAsync(ct);

            return AppResponse<CrmOpportunityCreatedResponse>.Success(
                new CrmOpportunityCreatedResponse { Id = opportunity.Id, Code = opportunity.Code },
                MessageConstants.MessageResponse.Success);
        }, cancellationToken: cancellationToken);
    }
}
