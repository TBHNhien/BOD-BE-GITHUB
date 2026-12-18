using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.CrmLeads.DTOs;
using Application.Handlers.CrmLeads.Queries.GetCrmLeadDetails;
using Application.Handlers.CrmOpportunities.Commands.UpdateCrmOpportunityDates;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmLeads.Commands.UpdateCrmLeadDates;

public class UpdateCrmLeadDatesCommandHandler(
    ICrmLeadRepository leadRepository,
    ICrmOpportunityRepository opportunityRepository,
    ICrmOpportunityStageHistoryRepository stageHistoryRepository,
    IMediator mediator,
    IUnitOfWork unitOfWork
) : IRequestHandler<UpdateCrmLeadDatesCommand, AppResponse<CrmLeadDetailResponse>>
{
    public async Task<AppResponse<CrmLeadDetailResponse>> Handle(
        UpdateCrmLeadDatesCommand request,
        CancellationToken cancellationToken)
    {
        var updateResult = await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var lead = await leadRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == request.Id,
                cancellationToken: ct);

            if (lead == null)
                return AppResponse.Fail(MessageConstants.Crm.LeadNotFound, statusCode: HttpStatusCode.NotFound);

            if (request.ConvertedAtSpecified)
            {
                if (lead.Status != CrmLeadStatus.CONVERTED)
                {
                    return AppResponse.Fail(
                        MessageConstants.Crm.LeadConvertedAtRequiresConvertedStatus,
                        statusCode: HttpStatusCode.BadRequest);
                }

                if (!request.ConvertedAt.HasValue)
                {
                    return AppResponse.Fail(
                        MessageConstants.Crm.LeadConvertedAtRequired,
                        statusCode: HttpStatusCode.BadRequest);
                }
            }

            var newCreatedAtUtc = request.CreatedAtSpecified && request.CreatedAt.HasValue
                ? UpdateCrmOpportunityDatesCommandHandler.NormalizeToUtc(request.CreatedAt.Value)
                : lead.CreatedAt;

            var newConvertedAtUtc = request.ConvertedAtSpecified && request.ConvertedAt.HasValue
                ? UpdateCrmOpportunityDatesCommandHandler.NormalizeToUtc(request.ConvertedAt.Value)
                : lead.ConvertedAt;

            var createdVnDate = newCreatedAtUtc.HasValue
                ? DateOnly.FromDateTime(newCreatedAtUtc.Value.AddHours(7))
                : (DateOnly?)null;
            var convertedVnDate = newConvertedAtUtc.HasValue
                ? DateOnly.FromDateTime(newConvertedAtUtc.Value.AddHours(7))
                : (DateOnly?)null;

            if (createdVnDate.HasValue && convertedVnDate.HasValue && convertedVnDate.Value < createdVnDate.Value)
            {
                return AppResponse.Fail(
                    MessageConstants.Crm.LeadConvertedAtBeforeCreatedAt,
                    statusCode: HttpStatusCode.BadRequest);
            }

            var linkedOptys = await opportunityRepository.GetAllAsync(
                predicate: o => o.LeadId == lead.Id,
                orderBy: q => q.OrderBy(o => o.CreatedAt).ThenBy(o => o.Id),
                cancellationToken: ct);

            var primaryOpty = linkedOptys.FirstOrDefault();

            if (request.ConvertedAtSpecified && convertedVnDate.HasValue && primaryOpty?.ClosedAt != null &&
                convertedVnDate.Value > primaryOpty.ClosedAt.Value)
            {
                return AppResponse.Fail(
                    MessageConstants.Crm.LeadConvertedAtAfterClosedAt,
                    statusCode: HttpStatusCode.BadRequest);
            }

            if (request.CreatedAtSpecified && createdVnDate.HasValue && linkedOptys.Count > 0)
            {
                var earliestOptyVnDate = linkedOptys
                    .Select(o =>
                    {
                        var effectiveOptyCreated = request.ConvertedAtSpecified && primaryOpty != null && o.Id == primaryOpty.Id
                            ? newConvertedAtUtc
                            : o.CreatedAt;
                        return effectiveOptyCreated.HasValue
                            ? DateOnly.FromDateTime(effectiveOptyCreated.Value.AddHours(7))
                            : (DateOnly?)null;
                    })
                    .Where(d => d.HasValue)
                    .Select(d => d!.Value)
                    .DefaultIfEmpty()
                    .Min();

                if (earliestOptyVnDate != default && createdVnDate.Value > earliestOptyVnDate)
                {
                    return AppResponse.Fail(
                        MessageConstants.Crm.LeadCreatedAtAfterOpportunity,
                        statusCode: HttpStatusCode.BadRequest);
                }
            }

            if (request.CreatedAtSpecified && newCreatedAtUtc.HasValue)
                lead.CreatedAt = newCreatedAtUtc.Value;

            if (request.ConvertedAtSpecified && newConvertedAtUtc.HasValue)
            {
                lead.ConvertedAt = newConvertedAtUtc.Value;

                if (primaryOpty != null)
                {
                    primaryOpty.CreatedAt = newConvertedAtUtc.Value;
                    opportunityRepository.Update(primaryOpty);

                    var histories = await stageHistoryRepository.GetAllAsync(
                        predicate: h => h.OpportunityId == primaryOpty.Id,
                        orderBy: q => q.OrderBy(h => h.Id),
                        cancellationToken: ct);

                    var initialHistory = histories.FirstOrDefault(h => h.FromStage == null)
                                         ?? histories.FirstOrDefault();
                    if (initialHistory != null)
                    {
                        initialHistory.ChangedAt = newConvertedAtUtc.Value;
                        stageHistoryRepository.Update(initialHistory);
                    }
                }
            }

            leadRepository.Update(lead);
            await leadRepository.SaveChangesAsync(ct);

            return AppResponse.Success(MessageConstants.MessageResponse.Success);
        }, cancellationToken: cancellationToken);

        if (!updateResult.Result)
        {
            return AppResponse<CrmLeadDetailResponse>.Fail(
                updateResult.Message,
                statusCode: (HttpStatusCode)updateResult.StatusCode);
        }

        return await mediator.Send(new GetCrmLeadDetailsQuery { Id = request.Id }, cancellationToken);
    }
}
