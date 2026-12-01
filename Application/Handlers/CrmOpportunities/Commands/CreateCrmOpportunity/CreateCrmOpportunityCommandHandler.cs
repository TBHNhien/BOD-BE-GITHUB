using System.Net;
using Application.Common.Helpers;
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
        if (!request.Stage.IsOpen())
        {
            return AppResponse<CrmOpportunityCreatedResponse>.Fail(
                "Cơ hội mới phải bắt đầu ở 1 trong 4 giai đoạn mở (DISCOVERY, EVALUATION, PROPOSAL, NEGOTIATION).",
                statusCode: HttpStatusCode.BadRequest);
        }

        if (request.LeadId.HasValue &&
            !await leadRepository.AnyAsync(l => l.Id == request.LeadId.Value, cancellationToken))
        {
            return AppResponse<CrmOpportunityCreatedResponse>.Fail("LeadId không tồn tại.", statusCode: HttpStatusCode.BadRequest);
        }

        if (request.PartnerId.HasValue &&
            !await partnerRepository.AnyAsync(p => p.Id == request.PartnerId.Value, cancellationToken))
        {
            return AppResponse<CrmOpportunityCreatedResponse>.Fail("PartnerId không tồn tại.", statusCode: HttpStatusCode.BadRequest);
        }

        var ownerUserId = request.OwnerUserId ?? currentUserService.UserId;
        if (ownerUserId.HasValue &&
            !await userRepository.AnyAsync(u => u.Id == ownerUserId.Value, cancellationToken))
        {
            return AppResponse<CrmOpportunityCreatedResponse>.Fail("OwnerUserId không tồn tại.", statusCode: HttpStatusCode.BadRequest);
        }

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
                    "Không thể sinh mã Opportunity duy nhất.",
                    statusCode: HttpStatusCode.Conflict);
            }

            var opportunity = new CrmOpportunity
            {
                Code = code,
                Name = request.Name,
                LeadId = request.LeadId,
                PartnerId = request.PartnerId,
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
                Notes = "Khởi tạo cơ hội kinh doanh"
            });

            await opportunityRepository.SaveChangesAsync(ct);

            return AppResponse<CrmOpportunityCreatedResponse>.Success(
                new CrmOpportunityCreatedResponse { Id = opportunity.Id, Code = opportunity.Code },
                "Tạo Opportunity thành công.");
        }, cancellationToken: cancellationToken);
    }
}
