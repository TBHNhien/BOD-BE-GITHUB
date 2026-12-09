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
using Domain.Entities.System;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmOpportunities.Commands.CloseWonCrmOpportunity;

public class CloseWonCrmOpportunityCommandHandler(
    ICrmOpportunityRepository opportunityRepository,
    ICrmOpportunityStageHistoryRepository stageHistoryRepository,
    ICrmLeadRepository leadRepository,
    IPartnerRepository partnerRepository,
    IVietnamProvinceRepository provinceRepository,
    IProjectRepository projectRepository,
    IProductRepository productRepository,
    ISaasCategoryRepository saasCategoryRepository,
    ISaasSubscriptionRepository saasSubscriptionRepository,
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

        var effectiveNeed = CrmLeadNeedTypeExtensions.Normalize(opportunity.NeedDescription ?? sourceLead?.NeedDescription);
        var isSaasNeed = effectiveNeed == nameof(CrmLeadNeedType.SAAS);
        var isDigitalTransformationNeed = effectiveNeed == nameof(CrmLeadNeedType.DIGITAL_TRANSFORMATION);
        var isProjectNeed = effectiveNeed == nameof(CrmLeadNeedType.PROJECT);

        var existingProjectId = request.ProjectId ?? opportunity.ProjectId;
        var existingSubscriptionId = request.SaasSubscriptionId ?? opportunity.SaasSubscriptionId;

        if (isSaasNeed && existingProjectId.HasValue)
        {
            return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(
                MessageConstants.Crm.SaasCannotLinkProject,
                statusCode: HttpStatusCode.BadRequest);
        }

        var shouldFulfillSaas = isSaasNeed
            || (!isProjectNeed && !isDigitalTransformationNeed && (existingSubscriptionId.HasValue || request.ProductId.HasValue));
        var shouldFulfillProject = isProjectNeed
            || isDigitalTransformationNeed
            || (!shouldFulfillSaas && existingProjectId.HasValue);

        VietnamProvince? province = null;
        if (request.ProvinceId.HasValue)
        {
            province = await provinceRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == request.ProvinceId.Value,
                asNoTracking: true,
                cancellationToken: cancellationToken);

            if (province == null)
                return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(MessageConstants.Partner.ProvinceNotFound, statusCode: HttpStatusCode.BadRequest);
        }

        var now = dateTimeService.UtcNow;
        var closedDate = request.ClosedAt ?? DateOnly.FromDateTime(now);
        var finalValue = request.FinalValue ?? opportunity.ExpectedValue;

        Project? linkedProject = null;
        if (shouldFulfillProject && existingProjectId.HasValue)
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

        SaasSubscription? linkedSubscription = null;
        Product? saasProduct = null;
        SaasCategory? saasCategory = null;
        var saasStartDate = request.SaasStartDate ?? closedDate;

        if (shouldFulfillSaas)
        {
            if (existingSubscriptionId.HasValue)
            {
                linkedSubscription = await saasSubscriptionRepository.FirstOrDefaultAsync(
                    predicate: s => s.Id == existingSubscriptionId.Value,
                    asNoTracking: true,
                    cancellationToken: cancellationToken);

                if (linkedSubscription == null)
                    return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(MessageConstants.Crm.SaasSubscriptionNotFound, statusCode: HttpStatusCode.BadRequest);

                var subLinkedElsewhere = await opportunityRepository.AnyAsync(
                    o => o.Id != opportunity.Id && o.SaasSubscriptionId == existingSubscriptionId.Value,
                    cancellationToken);
                if (subLinkedElsewhere)
                    return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(MessageConstants.Crm.SaasSubscriptionAlreadyLinked, statusCode: HttpStatusCode.Conflict);

                if (linkedSubscription.SaasCategoryId.HasValue)
                {
                    saasCategory = await saasCategoryRepository.FirstOrDefaultAsync(
                        predicate: c => c.Id == linkedSubscription.SaasCategoryId.Value,
                        asNoTracking: true,
                        cancellationToken: cancellationToken);
                }
            }
            else
            {
                if (!request.ProductId.HasValue)
                {
                    return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(
                        MessageConstants.Crm.SaasProductRequiredOnCloseWon,
                        statusCode: HttpStatusCode.BadRequest);
                }

                saasProduct = await productRepository.FirstOrDefaultAsync(
                    predicate: x => x.Id == request.ProductId.Value,
                    asNoTracking: true,
                    cancellationToken: cancellationToken);

                if (saasProduct == null)
                    return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(MessageConstants.Product.NotFound, statusCode: HttpStatusCode.BadRequest);

                if (request.SaasCategoryId.HasValue)
                {
                    saasCategory = await saasCategoryRepository.GetActiveByIdAsync(request.SaasCategoryId.Value, cancellationToken);
                    if (saasCategory == null)
                        return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(MessageConstants.SaasCategory.NotFoundOrInactive, statusCode: HttpStatusCode.BadRequest);

                    if (saasCategory.ProductId != saasProduct.Id)
                        return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(MessageConstants.Crm.SaasCategoryProductMismatch, statusCode: HttpStatusCode.BadRequest);
                }

                if (request.SaasEndDate.HasValue && request.SaasEndDate.Value < saasStartDate)
                {
                    return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(
                        MessageConstants.Crm.SaasEndDateBeforeStartDate,
                        statusCode: HttpStatusCode.BadRequest);
                }
            }
        }

        return await unitOfWork.ExecuteWithCodeRetryAsync<Project, AppResponse<CloseWonCrmOpportunityResultDto>>(async ct =>
        {
            var partnerCreated = false;
            var partnerActivated = false;
            var partner = existingPartner;

            if (partner == null)
            {
                var isNewDtPartner = isDigitalTransformationNeed && province != null;
                var customerName = isNewDtPartner
                    ? province!.Name
                    : (request.CustomerName ?? sourceLead?.CompanyName ?? opportunity.Name);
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
                    PartnerType = isNewDtPartner ? "GOVERNMENT" : "CUSTOMER",
                    ContactName = sourceLead?.ContactName,
                    Email = sourceLead?.Email,
                    Phone = sourceLead?.Phone,
                    TaxCode = request.TaxCode,
                    IsCustomer = true,
                    IsDigitalTransformation = isNewDtPartner,
                    ProvinceId = province?.Id,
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
                {
                    partner.Status = "ACTIVE";
                    partnerActivated = true;
                }
                partner.OnboardedDate ??= closedDate;
                partner.OwnerUserId ??= opportunity.OwnerUserId ?? currentUserService.UserId;
                partner.IndustryId ??= sourceLead?.IndustryId;
                if (!string.IsNullOrWhiteSpace(request.TaxCode))
                    partner.TaxCode = request.TaxCode;

                if (isDigitalTransformationNeed && !partner.IsDigitalTransformation && province != null)
                {
                    partner.IsDigitalTransformation = true;
                    partner.ProvinceId = province.Id;
                    partner.PartnerType = "GOVERNMENT";
                }
                else if (string.Equals(partner.PartnerType, "PARTNER", StringComparison.OrdinalIgnoreCase))
                {
                    partner.PartnerType = "BOTH";
                }

                partnerRepository.Update(partner);
            }

            ulong? projectId = null;
            string? projectCode = null;
            string? projectName = null;
            var projectCreated = false;

            ulong? saasSubscriptionId = null;
            ulong? saasProductId = null;
            string? saasProductName = null;
            ulong? saasCategoryId = null;
            string? saasCategoryName = null;
            var saasSubscriptionCreated = false;

            if (shouldFulfillProject)
            {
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
            }
            else if (shouldFulfillSaas)
            {
                if (linkedSubscription != null)
                {
                    saasSubscriptionId = linkedSubscription.Id;
                    saasProductId = linkedSubscription.ProductId;
                    saasProductName = linkedSubscription.ProductName;
                    saasCategoryId = linkedSubscription.SaasCategoryId;
                    saasCategoryName = saasCategory?.Name;
                }
                else
                {
                    var resolvedCycle = request.BillingCycle ?? saasCategory?.BillingCycle;
                    decimal? resolvedMrr = request.Mrr;
                    if (!resolvedMrr.HasValue && saasCategory?.Price is { } categoryPrice)
                    {
                        resolvedMrr = (resolvedCycle ?? saasCategory.BillingCycle).ToMonthlyAmount(categoryPrice);
                    }
                    else if (!resolvedMrr.HasValue)
                    {
                        resolvedMrr = resolvedCycle.HasValue
                            ? resolvedCycle.Value.ToMonthlyAmount(finalValue)
                            : finalValue;
                    }

                    var resolvedSaasStatus = request.SaasStatus ?? SaasSubscriptionStatus.NEW;
                    var resolvedSaasNotes = request.Notes ?? opportunity.Notes;
                    if (resolvedSaasNotes is { Length: > 2000 })
                        resolvedSaasNotes = resolvedSaasNotes[..2000];

                    var newSubscription = new SaasSubscription
                    {
                        PartnerId = partner.Id,
                        CustomerName = partner.Name,
                        ProductId = saasProduct!.Id,
                        ProductName = saasProduct.Name,
                        SaasCategoryId = saasCategory?.Id,
                        BillingCycle = resolvedCycle,
                        ListPrice = saasCategory?.Price,
                        Mrr = resolvedMrr,
                        StartDate = saasStartDate,
                        EndDate = request.SaasEndDate,
                        Status = resolvedSaasStatus,
                        RenewedAt = resolvedSaasStatus == SaasSubscriptionStatus.RENEWED ? request.SaasEndDate : null,
                        Notes = resolvedSaasNotes
                    };

                    saasSubscriptionRepository.Add(newSubscription);
                    await saasSubscriptionRepository.SaveChangesAsync(ct);

                    saasSubscriptionId = newSubscription.Id;
                    saasProductId = newSubscription.ProductId;
                    saasProductName = newSubscription.ProductName;
                    saasCategoryId = newSubscription.SaasCategoryId;
                    saasCategoryName = saasCategory?.Name;
                    saasSubscriptionCreated = true;
                }
            }

            var fromStage = opportunity.Stage;
            opportunity.PartnerId = partner.Id;
            opportunity.NeedDescription = effectiveNeed;
            opportunity.ProjectId = projectId;
            opportunity.SaasSubscriptionId = saasSubscriptionId;
            opportunity.Stage = CrmPipelineStage.CLOSED_WON;
            opportunity.ExpectedValue = finalValue;
            opportunity.Probability = 100;
            opportunity.ClosedAt = closedDate;
            opportunityRepository.Update(opportunity);

            var defaultHistoryNote = projectId.HasValue
                ? (projectCreated ? $"Chốt thắng & khởi tạo dự án {projectCode}" : $"Chốt thắng & liên kết dự án {projectCode}")
                : saasSubscriptionId.HasValue
                    ? (saasSubscriptionCreated ? $"Chốt thắng & khởi tạo thuê bao SaaS ({saasProductName})" : $"Chốt thắng & liên kết thuê bao SaaS ({saasProductName})")
                    : "Chốt thắng cơ hội";

            stageHistoryRepository.Add(new CrmOpportunityStageHistory
            {
                OpportunityId = opportunity.Id,
                FromStage = fromStage,
                ToStage = CrmPipelineStage.CLOSED_WON,
                ExpectedValue = finalValue,
                Probability = 100,
                ChangedByUserId = currentUserService.UserId,
                ChangedAt = now,
                Notes = string.IsNullOrWhiteSpace(request.Notes) ? defaultHistoryNote : request.Notes
            });

            await opportunityRepository.SaveChangesAsync(ct);

            return AppResponse<CloseWonCrmOpportunityResultDto>.Success(new CloseWonCrmOpportunityResultDto
            {
                OpportunityId = opportunity.Id,
                OpportunityCode = opportunity.Code,
                PartnerId = partner.Id,
                PartnerCode = partner.Code,
                PartnerName = partner.Name,
                PartnerStatus = partner.Status,
                PartnerCreated = partnerCreated,
                PartnerActivated = partnerActivated,
                ProjectId = projectId,
                ProjectCode = projectCode,
                ProjectName = projectName,
                ProjectCreated = projectCreated,
                NeedDescription = effectiveNeed,
                NeedDescriptionLabel = CrmLeadNeedTypeExtensions.GetDisplayLabel(effectiveNeed),
                SaasSubscriptionId = saasSubscriptionId,
                SaasProductId = saasProductId,
                SaasProductName = saasProductName,
                SaasCategoryId = saasCategoryId,
                SaasCategoryName = saasCategoryName,
                SaasSubscriptionCreated = saasSubscriptionCreated,
                FinalValue = finalValue,
                ClosedAt = closedDate
            }, MessageConstants.MessageResponse.Success);
        }, cancellationToken: cancellationToken);
    }
}
