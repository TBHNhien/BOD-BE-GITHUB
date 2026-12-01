using System.Net;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.CrmOpportunities.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmOpportunities.Commands.CloseWonCrmOpportunity;

public class CloseWonCrmOpportunityCommandHandler(
    ICrmOpportunityRepository opportunityRepository,
    ICrmOpportunityStageHistoryRepository stageHistoryRepository,
    ICrmLeadRepository leadRepository,
    IPartnerRepository partnerRepository,
    IProjectRepository projectRepository,
    ICurrentUserService currentUserService,
    IDateTimeService dateTimeService,
    IUnitOfWork unitOfWork
) : IRequestHandler<CloseWonCrmOpportunityCommand, AppResponse<CloseWonCrmOpportunityResultDto>>
{
    public async Task<AppResponse<CloseWonCrmOpportunityResultDto>> Handle(
        CloseWonCrmOpportunityCommand request,
        CancellationToken cancellationToken)
    {
        var opportunity = await opportunityRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == request.Id,
            cancellationToken: cancellationToken);

        if (opportunity == null)
            return AppResponse<CloseWonCrmOpportunityResultDto>.Fail("Không tìm thấy Opportunity.", statusCode: HttpStatusCode.NotFound);

        if (!opportunity.Stage.IsOpen())
            return AppResponse<CloseWonCrmOpportunityResultDto>.Fail("Opportunity đã đóng trước đó.", statusCode: HttpStatusCode.Conflict);

        var targetProjectId = request.ProjectId ?? opportunity.ProjectId;
        if (targetProjectId.HasValue)
        {
            if (!await projectRepository.AnyAsync(p => p.Id == targetProjectId.Value, cancellationToken))
                return AppResponse<CloseWonCrmOpportunityResultDto>.Fail("ProjectId không tồn tại.", statusCode: HttpStatusCode.BadRequest);

            var projectLinkedElsewhere = await opportunityRepository.AnyAsync(
                o => o.Id != opportunity.Id && o.ProjectId == targetProjectId.Value,
                cancellationToken);
            if (projectLinkedElsewhere)
                return AppResponse<CloseWonCrmOpportunityResultDto>.Fail("Project này đã được gắn với một Opportunity khác.", statusCode: HttpStatusCode.Conflict);
        }

        CrmLead? sourceLead = null;
        if (opportunity.LeadId.HasValue)
        {
            sourceLead = await leadRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == opportunity.LeadId.Value,
                asNoTracking: true,
                cancellationToken: cancellationToken);
        }

        Partner? existingPartner = null;
        if (opportunity.PartnerId.HasValue)
        {
            existingPartner = await partnerRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == opportunity.PartnerId.Value,
                cancellationToken: cancellationToken);
        }

        var now = dateTimeService.UtcNow;
        var closedDate = request.ClosedAt ?? DateOnly.FromDateTime(now);
        var finalValue = request.FinalValue ?? opportunity.ExpectedValue;

        return await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var partnerCreated = false;
            var partner = existingPartner;

            if (partner == null)
            {
                var customerName = request.CustomerName ?? sourceLead?.CompanyName ?? opportunity.Name;
                if (customerName.Length > 200)
                    customerName = customerName[..200];

                var partnerCode = await EntityCodeGenerator.GenerateAsync(
                    customerName,
                    "CUST",
                    partnerRepository.CodeExistsAsync,
                    ct);

                if (partnerCode == null)
                {
                    return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(
                        "Không thể sinh mã khách hàng/đối tác duy nhất.",
                        statusCode: HttpStatusCode.Conflict);
                }

                partner = new Partner
                {
                    Code = partnerCode,
                    Name = customerName,
                    PartnerType = "CUSTOMER",
                    ContactName = sourceLead?.ContactName,
                    Email = sourceLead?.Email,
                    Phone = sourceLead?.Phone,
                    TaxCode = request.TaxCode,
                    IsCustomer = true,
                    OnboardedDate = closedDate,
                    IndustryId = sourceLead?.IndustryId,
                    OwnerUserId = opportunity.OwnerUserId ?? currentUserService.UserId,
                    Status = "ACTIVE"
                };

                partnerRepository.Add(partner);
                await partnerRepository.SaveChangesAsync(ct);
                partnerCreated = true;
            }
            else
            {
                partner.IsCustomer = true;
                partner.OnboardedDate ??= closedDate;
                partner.OwnerUserId ??= opportunity.OwnerUserId ?? currentUserService.UserId;
                partner.IndustryId ??= sourceLead?.IndustryId;
                if (!string.IsNullOrWhiteSpace(request.TaxCode))
                    partner.TaxCode = request.TaxCode;

                if (string.Equals(partner.PartnerType, "PARTNER", StringComparison.OrdinalIgnoreCase))
                    partner.PartnerType = "BOTH";

                partnerRepository.Update(partner);
            }

            var fromStage = opportunity.Stage;
            opportunity.PartnerId = partner.Id;
            opportunity.ProjectId = targetProjectId;
            opportunity.Stage = CrmPipelineStage.CLOSED_WON;
            opportunity.ExpectedValue = finalValue;
            opportunity.Probability = 100;
            opportunity.ClosedAt = closedDate;
            opportunityRepository.Update(opportunity);

            stageHistoryRepository.Add(new CrmOpportunityStageHistory
            {
                OpportunityId = opportunity.Id,
                FromStage = fromStage,
                ToStage = CrmPipelineStage.CLOSED_WON,
                ExpectedValue = finalValue,
                Probability = 100,
                ChangedByUserId = currentUserService.UserId,
                ChangedAt = now,
                Notes = string.IsNullOrWhiteSpace(request.Notes)
                    ? $"Chốt thắng & kích hoạt khách hàng {partner.Code}"
                    : request.Notes
            });

            await opportunityRepository.SaveChangesAsync(ct);

            return AppResponse<CloseWonCrmOpportunityResultDto>.Success(new CloseWonCrmOpportunityResultDto
            {
                OpportunityId = opportunity.Id,
                OpportunityCode = opportunity.Code,
                PartnerId = partner.Id,
                PartnerCode = partner.Code,
                PartnerName = partner.Name,
                PartnerCreated = partnerCreated,
                ProjectId = opportunity.ProjectId,
                FinalValue = finalValue,
                ClosedAt = closedDate
            }, "Chốt thắng Opportunity và kích hoạt Khách hàng thành công.");
        }, cancellationToken: cancellationToken);
    }
}
