using System.Net;
using Application.Common.Constants;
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

namespace Application.Handlers.CrmOpportunities.Commands.CloseWonCrmOpportunity;

public class CloseWonCrmOpportunityCommandHandler(
    ICrmOpportunityRepository opportunityRepository,
    ICrmOpportunityStageHistoryRepository stageHistoryRepository,
    ICrmLeadRepository leadRepository,
    IPartnerRepository partnerRepository,
    IProjectRepository projectRepository,
    IUserRepository userRepository,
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
            return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(MessageConstants.Crm.OpportunityNotFound, statusCode: HttpStatusCode.NotFound);

        if (!opportunity.Stage.IsOpen())
            return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(MessageConstants.Crm.OpportunityAlreadyClosed, statusCode: HttpStatusCode.Conflict);

        if (request.ManagerUserId.HasValue &&
            !await userRepository.AnyAsync(u => u.Id == request.ManagerUserId.Value, cancellationToken))
        {
            return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(MessageConstants.User.NotFound, statusCode: HttpStatusCode.BadRequest);
        }

        var existingProjectId = request.ProjectId ?? opportunity.ProjectId;
        Project? linkedProject = null;
        if (existingProjectId.HasValue)
        {
            linkedProject = await projectRepository.FirstOrDefaultAsync(
                predicate: p => p.Id == existingProjectId.Value,
                asNoTracking: true,
                cancellationToken: cancellationToken);

            if (linkedProject == null)
                return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(MessageConstants.Project.NotFound, statusCode: HttpStatusCode.BadRequest);

            var projectLinkedElsewhere = await opportunityRepository.AnyAsync(
                o => o.Id != opportunity.Id && o.ProjectId == existingProjectId.Value,
                cancellationToken);
            if (projectLinkedElsewhere)
                return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(MessageConstants.Crm.ProjectAlreadyLinked, statusCode: HttpStatusCode.Conflict);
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

        return await unitOfWork.ExecuteWithCodeRetryAsync<Project, AppResponse<CloseWonCrmOpportunityResultDto>>(async ct =>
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
                        MessageConstants.Partner.AlreadyExists,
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
                if (string.Equals(partner.Status, "DRAFT", StringComparison.OrdinalIgnoreCase))
                    partner.Status = "ACTIVE";
                partner.OnboardedDate ??= closedDate;
                partner.OwnerUserId ??= opportunity.OwnerUserId ?? currentUserService.UserId;
                partner.IndustryId ??= sourceLead?.IndustryId;
                if (!string.IsNullOrWhiteSpace(request.TaxCode))
                    partner.TaxCode = request.TaxCode;

                if (string.Equals(partner.PartnerType, "PARTNER", StringComparison.OrdinalIgnoreCase))
                    partner.PartnerType = "BOTH";

                partnerRepository.Update(partner);
            }

            ulong projectId;
            string projectCode;
            string projectName;
            var projectCreated = false;

            if (linkedProject != null)
            {
                projectId = linkedProject.Id;
                projectCode = linkedProject.Code;
                projectName = linkedProject.Name;
            }
            else
            {
                var resolvedProjectName = string.IsNullOrWhiteSpace(request.ProjectName)
                    ? opportunity.Name
                    : request.ProjectName;
                if (resolvedProjectName.Length > 200)
                    resolvedProjectName = resolvedProjectName[..200];

                var resolvedDescription = request.ProjectDescription ?? opportunity.Notes ?? sourceLead?.NeedDescription;
                if (resolvedDescription is { Length: > 2000 })
                    resolvedDescription = resolvedDescription[..2000];

                var generatedProjectCode = await EntityCodeGenerator.GenerateAsync(
                    resolvedProjectName,
                    "PROJECT",
                    projectRepository.CodeExistsAsync,
                    ct);

                if (generatedProjectCode == null)
                {
                    return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(
                        MessageConstants.Project.AlreadyExists,
                        statusCode: HttpStatusCode.Conflict);
                }

                var newProject = new Project
                {
                    Code = generatedProjectCode,
                    Name = resolvedProjectName,
                    Description = resolvedDescription,
                    CustomerPartnerId = partner.Id,
                    ManagerUserId = request.ManagerUserId,
                    Status = nameof(ProjectStatus.PLANNED),
                    ScheduleStatus = nameof(ScheduleStatus.NOT_ASSESSED),
                    Currency = "VND",
                    ReceiptsIncludeVat = true,
                    StartDate = request.ProjectStartDate,
                    Revision = 1
                };

                var industryId = sourceLead?.IndustryId ?? partner.IndustryId;
                if (industryId.HasValue)
                    newProject.ProjectIndustries.Add(new ProjectIndustry { IndustryId = industryId.Value });

                if (opportunity.OwnerUserId.HasValue)
                    newProject.SalesAccounts.Add(new ProjectSalesAccount { UserId = opportunity.OwnerUserId.Value });

                projectRepository.Add(newProject);
                await projectRepository.SaveChangesAsync(ct);

                projectId = newProject.Id;
                projectCode = newProject.Code;
                projectName = newProject.Name;
                projectCreated = true;
            }

            var fromStage = opportunity.Stage;
            opportunity.PartnerId = partner.Id;
            opportunity.ProjectId = projectId;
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
                    ? $"Chốt thắng & khởi tạo dự án {projectCode}"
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
                ProjectId = projectId,
                ProjectCode = projectCode,
                ProjectName = projectName,
                ProjectCreated = projectCreated,
                FinalValue = finalValue,
                ClosedAt = closedDate
            }, MessageConstants.MessageResponse.Success);
        }, cancellationToken: cancellationToken);
    }
}
