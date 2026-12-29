using System.Net;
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

namespace Application.Handlers.CrmCustomers.Commands.CreateCrmCrossSell;

public class CreateCrmCrossSellCommandHandler(
    IPartnerRepository partnerRepository,
    ICrmOpportunityRepository opportunityRepository,
    ICrmOpportunityStageHistoryRepository stageHistoryRepository,
    IUserRepository userRepository,
    ICurrentUserService currentUserService,
    IDateTimeService dateTimeService,
    IUnitOfWork unitOfWork
) : IRequestHandler<CreateCrmCrossSellCommand, AppResponse<CrmOpportunityCreatedResponse>>
{
    public async Task<AppResponse<CrmOpportunityCreatedResponse>> Handle(
        CreateCrmCrossSellCommand request,
        CancellationToken cancellationToken)
    {
        var customer = await partnerRepository.FirstOrDefaultAsync(
            predicate: p => p.Id == request.CustomerId,
            asNoTracking: true,
            cancellationToken: cancellationToken);

        if (customer == null)
            return AppResponse<CrmOpportunityCreatedResponse>.Fail(L.Get("Crm_CustomerOrPartnerNotFound"), statusCode: HttpStatusCode.NotFound);

        var ownerUserId = request.OwnerUserId ?? customer.OwnerUserId ?? currentUserService.UserId;
        if (ownerUserId.HasValue &&
            !await userRepository.AnyAsync(u => u.Id == ownerUserId.Value, cancellationToken))
        {
            return AppResponse<CrmOpportunityCreatedResponse>.Fail(L.Get("Crm_OwnerUserNotFound"), statusCode: HttpStatusCode.BadRequest);
        }

        var initialStage = CrmPipelineStage.DISCOVERY;
        var probability = request.Probability ?? initialStage.GetDefaultProbability();

        return await unitOfWork.ExecuteWithCodeRetryAsync<CrmOpportunity, AppResponse<CrmOpportunityCreatedResponse>>(async ct =>
        {
            var code = await EntityCodeGenerator.GenerateAsync(
                "OP-" + customer.Code,
                "OPTY",
                opportunityRepository.CodeExistsAsync,
                ct);

            if (code == null)
            {
                return AppResponse<CrmOpportunityCreatedResponse>.Fail(
                    L.Get("Crm_CannotGenerateOpportunityCode"),
                    statusCode: HttpStatusCode.Conflict);
            }

            var opportunity = new CrmOpportunity
            {
                Code = code,
                Name = request.Name,
                PartnerId = customer.Id,
                OpportunityType = request.OpportunityType,
                Stage = initialStage,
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
                ToStage = initialStage,
                ExpectedValue = opportunity.ExpectedValue,
                Probability = opportunity.Probability,
                ChangedByUserId = currentUserService.UserId,
                ChangedAt = dateTimeService.UtcNow,
                Notes = L.Get("Crm_CrossSellNote", request.OpportunityType, customer.Code)
            });

            await opportunityRepository.SaveChangesAsync(ct);

            return AppResponse<CrmOpportunityCreatedResponse>.Success(
                new CrmOpportunityCreatedResponse { Id = opportunity.Id, Code = opportunity.Code },
                L.Get("Crm_CrossSellCreatedSuccess"));
        }, cancellationToken: cancellationToken);
    }
}
