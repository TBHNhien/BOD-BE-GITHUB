using System.Net;
using Application.Common.Constants;
using Application.Common.Extensions;
using Application.Common.Helpers;
using Application.Common.Localization;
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
    IPartnerContactRepository partnerContactRepository,
    IVietnamProvinceRepository provinceRepository,
    IProjectRepository projectRepository,
    IProductRepository productRepository,
    ISaasCategoryRepository saasCategoryRepository,
    ISaasSubscriptionRepository saasSubscriptionRepository,
    ISaasContractRepository saasContractRepository,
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
        {
            // Idempotent re-close for already CLOSED_WON SaaS/MebiOS opportunities (§4 & §8.4)
            if (opportunity.Stage == CrmPipelineStage.CLOSED_WON && opportunity.SaasSubscriptionId.HasValue)
            {
                return await HandleIdempotentSaasCloseWonAsync(opportunity, request, cancellationToken);
            }

            return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(MessageConstants.Crm.OpportunityAlreadyClosed, statusCode: HttpStatusCode.Conflict);
        }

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

        if (!shouldFulfillSaas && (request.Cost.HasValue || request.CommissionAmount.HasValue || !string.IsNullOrWhiteSpace(request.CostNote)))
        {
            return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(
                L.Get("Crm_CostOnlyForSaas"),
                statusCode: HttpStatusCode.BadRequest);
        }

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

        var saasStartDate = request.SaasStartDate ?? closedDate;
        if (shouldFulfillSaas && !existingSubscriptionId.HasValue &&
            request.SaasEndDate is { } endDate && endDate < saasStartDate)
        {
            return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(
                MessageConstants.Crm.SaasEndDateBeforeStartDate,
                statusCode: HttpStatusCode.BadRequest);
        }

        return await unitOfWork.ExecuteWithCodeRetryAsync<Project, AppResponse<CloseWonCrmOpportunityResultDto>>(async ct =>
        {
            var partnerCreated = false;
            var partnerActivated = false;
            var partner = existingPartner;
            PartnerContact? createdLeadContact = null;
            SaasSubscription? linkedSubscription = null;
            Product? saasProduct = null;
            SaasCategory? saasCategory = null;
            if (shouldFulfillSaas)
            {
                if (existingSubscriptionId is { } subscriptionId)
                {
                    linkedSubscription = await saasSubscriptionRepository.GetForUpdateAsync(subscriptionId, ct);
                    if (linkedSubscription == null)
                        return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(MessageConstants.Crm.SaasSubscriptionNotFound, statusCode: HttpStatusCode.BadRequest);

                    var expectedPartnerId = opportunity.PartnerId ?? sourceLead?.PartnerId;
                    if (linkedSubscription.PartnerId is not { } linkedPartnerId ||
                        (expectedPartnerId.HasValue && expectedPartnerId.Value != linkedPartnerId))
                    {
                        return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(
                            L.Get("Crm_SaasSubscriptionCustomerMismatch"),
                            statusCode: HttpStatusCode.BadRequest);
                    }

                    partner = await partnerRepository.GetForUpdateAsync(linkedPartnerId, ct);
                    if (partner == null || !partner.IsCustomer)
                        return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(MessageConstants.Project.CustomerInvalid, statusCode: HttpStatusCode.BadRequest);

                    if ((request.ProductId.HasValue && request.ProductId != linkedSubscription.ProductId) ||
                        (request.SaasCategoryId.HasValue && request.SaasCategoryId != linkedSubscription.SaasCategoryId))
                    {
                        return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(
                            L.Get("Crm_SaasProductPackageMismatch"),
                            statusCode: HttpStatusCode.BadRequest);
                    }
                }
                else if (partner != null)
                {
                    partner = await partnerRepository.GetForUpdateAsync(partner.Id, ct);
                    if (partner == null)
                        return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(MessageConstants.Project.CustomerInvalid, statusCode: HttpStatusCode.BadRequest);
                }

                var productId = linkedSubscription == null ? request.ProductId : linkedSubscription.ProductId;
                if (!productId.HasValue)
                {
                    return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(
                        linkedSubscription == null ? MessageConstants.Crm.SaasProductRequiredOnCloseWon : MessageConstants.Product.NotFound,
                        statusCode: HttpStatusCode.BadRequest);
                }

                var categoryId = linkedSubscription == null ? request.SaasCategoryId : linkedSubscription.SaasCategoryId;
                if (!categoryId.HasValue)
                    return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(MessageConstants.SaasCategory.Required, statusCode: HttpStatusCode.BadRequest);

                saasProduct = await productRepository.FirstOrDefaultAsync(
                    predicate: x => x.Id == productId.Value,
                    asNoTracking: true,
                    cancellationToken: ct);

                if (saasProduct == null)
                    return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(MessageConstants.Product.NotFound, statusCode: HttpStatusCode.BadRequest);

                saasCategory = await saasCategoryRepository.GetForUpdateAsync(categoryId.Value, ct);
                if (saasCategory == null || (linkedSubscription == null && !saasCategory.IsActive))
                    return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(MessageConstants.SaasCategory.NotFoundOrInactive, statusCode: HttpStatusCode.BadRequest);

                if (saasCategory.ProductId != saasProduct.Id)
                    return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(MessageConstants.Crm.SaasCategoryProductMismatch, statusCode: HttpStatusCode.BadRequest);
            }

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

                var sourceLeadIndustryIds = sourceLead != null
                    ? await leadRepository.GetIndustryIdsAsync(sourceLead.Id, ct)
                    : [];
                if (sourceLeadIndustryIds.Count == 0 && sourceLead?.IndustryId is { } fallbackLeadIndustryId)
                    sourceLeadIndustryIds = [fallbackLeadIndustryId];

                partner = new Partner
                {
                    Code = partnerCode,
                    Name = customerName,
                    PartnerType = isNewDtPartner ? "GOVERNMENT" : "CUSTOMER",
                    Email = sourceLead?.Email,
                    Phone = sourceLead?.Phone,
                    TaxCode = request.TaxCode,
                    IsCustomer = true,
                    IsDigitalTransformation = isNewDtPartner,
                    ProvinceId = province?.Id,
                    OnboardedDate = closedDate,
                    IndustryId = sourceLeadIndustryIds.Count > 0 ? sourceLeadIndustryIds[0] : sourceLead?.IndustryId,
                    OwnerUserId = opportunity.OwnerUserId ?? currentUserService.UserId,
                    Status = "ACTIVE"
                };

                partnerRepository.Add(partner);
                await partnerRepository.SaveChangesAsync(ct);
                if (sourceLeadIndustryIds.Count > 0)
                {
                    await partnerRepository.SyncIndustriesAsync(partner.Id, sourceLeadIndustryIds, ct);
                    await partnerRepository.SaveChangesAsync(ct);
                }
                if (!string.IsNullOrWhiteSpace(sourceLead?.ContactName))
                {
                    createdLeadContact = new PartnerContact
                    {
                        PartnerId = partner.Id,
                        Name = sourceLead.ContactName.Trim(),
                        Email = string.IsNullOrWhiteSpace(sourceLead.Email) ? null : sourceLead.Email.Trim(),
                        Phone = string.IsNullOrWhiteSpace(sourceLead.Phone) ? null : sourceLead.Phone.Trim()
                    };
                    partnerContactRepository.Add(createdLeadContact);
                    await partnerContactRepository.SaveChangesAsync(ct);
                }
                partnerCreated = true;
            }
            else
            {
                var sourceLeadIndustryIds = sourceLead != null
                    ? await leadRepository.GetIndustryIdsAsync(sourceLead.Id, ct)
                    : [];
                if (sourceLeadIndustryIds.Count == 0 && sourceLead?.IndustryId is { } fallbackLeadIndustryId)
                    sourceLeadIndustryIds = [fallbackLeadIndustryId];

                partner.IsCustomer = true;
                if (string.Equals(partner.Status, "DRAFT", StringComparison.OrdinalIgnoreCase))
                {
                    partner.Status = "ACTIVE";
                    partnerActivated = true;
                }
                partner.OnboardedDate ??= closedDate;
                partner.OwnerUserId ??= opportunity.OwnerUserId ?? currentUserService.UserId;
                partner.IndustryId ??= sourceLeadIndustryIds.Count > 0 ? sourceLeadIndustryIds[0] : sourceLead?.IndustryId;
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
                if (sourceLeadIndustryIds.Count > 0)
                {
                    var existingPartnerIndustries = await partnerRepository.GetIndustryIdsAsync(partner.Id, ct);
                    if (existingPartnerIndustries.Count == 0)
                        await partnerRepository.SyncIndustriesAsync(partner.Id, sourceLeadIndustryIds, ct);
                }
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
            ulong? saasContractId = null;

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

                    if (createdLeadContact != null)
                        newProject.ProjectContacts.Add(new ProjectContact { PartnerContactId = createdLeadContact.Id, CreatedAt = now });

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
                    if (request.AccountCount.HasValue)
                        linkedSubscription.AccountCount = request.AccountCount;
                    // The subscription may already carry the commission of an earlier won deal.
                    if (request.CommissionAmount.HasValue)
                        linkedSubscription.CommissionAmount = (linkedSubscription.CommissionAmount ?? 0m) + request.CommissionAmount.Value;

                    saasSubscriptionId = linkedSubscription.Id;
                    saasProductId = linkedSubscription.ProductId;
                    saasProductName = linkedSubscription.ProductName;
                    saasCategoryId = linkedSubscription.SaasCategoryId;
                    saasCategoryName = saasCategory!.Name;
                }
                else
                {
                    var category = saasCategory!;
                    var resolvedCycle = request.BillingCycle ?? category.BillingCycle;
                    decimal? resolvedMrr = request.Mrr;
                    if (!resolvedMrr.HasValue && category.Price is { } categoryPrice)
                    {
                        resolvedMrr = resolvedCycle.ToMonthlyAmount(categoryPrice);
                    }
                    else if (!resolvedMrr.HasValue && resolvedCycle != SaasBillingCycle.ONE_TIME)
                    {
                        resolvedMrr = resolvedCycle.ToMonthlyAmount(finalValue);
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
                        SaasCategoryId = category.Id,
                        BillingCycle = resolvedCycle,
                        ListPrice = category.Price,
                        Mrr = resolvedMrr,
                        AccountCount = request.AccountCount,
                        CommissionAmount = request.CommissionAmount,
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
                    saasCategoryName = category.Name;
                    saasSubscriptionCreated = true;
                }

                // Create minimal financial contract record linked to this won opportunity and subscription (§5.2)
                var contractNotes = request.Notes ?? opportunity.Notes;
                if (contractNotes is { Length: > 2000 })
                    contractNotes = contractNotes[..2000];

                var contractBillingCycle = request.BillingCycle
                    ?? linkedSubscription?.BillingCycle
                    ?? saasCategory?.BillingCycle
                    ?? SaasBillingCycle.MONTHLY;

                var saasContract = new SaasContract
                {
                    OpportunityId = opportunity.Id,
                    SubscriptionId = saasSubscriptionId!.Value,
                    ProductId = saasProductId!.Value,
                    PartnerId = partner.Id,
                    ContractValue = finalValue,
                    SignedAt = closedDate,
                    StartDate = request.SaasStartDate ?? linkedSubscription?.StartDate ?? saasStartDate,
                    EndDate = request.SaasEndDate ?? linkedSubscription?.EndDate,
                    BillingCycle = contractBillingCycle,
                    Currency = "VND",
                    Status = SaasContractStatus.CONFIRMED,
                    Notes = contractNotes
                };

                saasContractRepository.Add(saasContract);
                await saasContractRepository.SaveChangesAsync(ct);
                saasContractId = saasContract.Id;
            }

            var fromStage = opportunity.Stage;
            opportunity.PartnerId = partner.Id;
            opportunity.NeedDescription = effectiveNeed;
            opportunity.ProjectId = projectId;
            opportunity.SaasSubscriptionId = saasSubscriptionId;
            if (shouldFulfillSaas)
            {
                opportunity.Cost = request.Cost;
                opportunity.CostNote = request.CostNote;
            }
            opportunity.Stage = CrmPipelineStage.CLOSED_WON;
            opportunity.ExpectedValue = finalValue;
            opportunity.Probability = 100;
            opportunity.ClosedAt = closedDate;
            opportunityRepository.Update(opportunity);

            var defaultHistoryNote = projectId.HasValue
                ? (projectCreated ? L.Get("Crm_CloseWonCreatedProjectNote", projectCode ?? string.Empty) : L.Get("Crm_CloseWonLinkedProjectNote", projectCode ?? string.Empty))
                : saasSubscriptionId.HasValue
                    ? (saasSubscriptionCreated ? L.Get("Crm_CloseWonCreatedSaasNote", saasProductName ?? string.Empty) : L.Get("Crm_CloseWonLinkedSaasNote", saasProductName ?? string.Empty))
                    : L.Get("Crm_CloseWonGenericNote");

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
                NeedDescriptionLabel = LocalizedEnumExtensions.GetLocalizedDisplayLabel(effectiveNeed),
                SaasSubscriptionId = saasSubscriptionId,
                SaasProductId = saasProductId,
                SaasProductName = saasProductName,
                SaasCategoryId = saasCategoryId,
                SaasCategoryName = saasCategoryName,
                SaasSubscriptionCreated = saasSubscriptionCreated,
                SaasContractId = saasContractId,
                Cost = opportunity.Cost,
                CostNote = opportunity.CostNote,
                FinalValue = finalValue,
                ClosedAt = closedDate
            }, MessageConstants.MessageResponse.Success);
        }, cancellationToken: cancellationToken);
    }

    private Task<AppResponse<CloseWonCrmOpportunityResultDto>> HandleIdempotentSaasCloseWonAsync(
        CrmOpportunity opportunity,
        CloseWonCrmOpportunityCommand request,
        CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var contract = await saasContractRepository.GetByOpportunityIdForUpdateAsync(opportunity.Id, ct);
            var subscription = await saasSubscriptionRepository.FirstOrDefaultAsync(
                predicate: s => s.Id == opportunity.SaasSubscriptionId!.Value,
                asNoTracking: !request.CommissionAmountSpecified,
                cancellationToken: ct);
            var partner = opportunity.PartnerId.HasValue
                ? await partnerRepository.FirstOrDefaultAsync(
                    predicate: p => p.Id == opportunity.PartnerId.Value,
                    asNoTracking: true,
                    cancellationToken: ct)
                : null;
            var category = subscription?.SaasCategoryId.HasValue == true
                ? await saasCategoryRepository.FirstOrDefaultAsync(
                    predicate: c => c.Id == subscription.SaasCategoryId.Value,
                    asNoTracking: true,
                    cancellationToken: ct)
                : null;

            var newFinalValue = request.FinalValue ?? opportunity.ExpectedValue;
            var newClosedAt = request.ClosedAt ?? opportunity.ClosedAt ?? DateOnly.FromDateTime(dateTimeService.UtcNow);

            if (contract != null && newFinalValue != contract.ContractValue)
            {
                var scheduled = await saasContractRepository.GetScheduledAmountAsync(contract.Id, null, ct);
                if (newFinalValue < scheduled)
                {
                    return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(
                        L.Get("Crm_ContractValueLessThanScheduled", newFinalValue, scheduled),
                        statusCode: HttpStatusCode.Conflict);
                }

                var collected = await saasContractRepository.GetCollectedAmountAsync(contract.Id, ct);
                if (newFinalValue < collected)
                {
                    return AppResponse<CloseWonCrmOpportunityResultDto>.Fail(
                        L.Get("Crm_ContractValueLessThanCollected", newFinalValue, collected),
                        statusCode: HttpStatusCode.Conflict);
                }
            }

            if (request.FinalValue.HasValue)
                opportunity.ExpectedValue = newFinalValue;
            if (request.ClosedAt.HasValue)
                opportunity.ClosedAt = newClosedAt;
            if (request.CostSpecified)
                opportunity.Cost = request.Cost;
            if (request.CostNoteSpecified)
                opportunity.CostNote = request.CostNote;
            if (request.CommissionAmountSpecified && subscription != null)
                subscription.CommissionAmount = request.CommissionAmount;
            opportunityRepository.Update(opportunity);

            if (contract != null)
            {
                if (request.FinalValue.HasValue)
                    contract.ContractValue = newFinalValue;
                if (request.ClosedAt.HasValue)
                    contract.SignedAt = newClosedAt;
                saasContractRepository.Update(contract);
            }

            await opportunityRepository.SaveChangesAsync(ct);

            var effectiveNeed = CrmLeadNeedTypeExtensions.Normalize(opportunity.NeedDescription);
            return AppResponse<CloseWonCrmOpportunityResultDto>.Success(new CloseWonCrmOpportunityResultDto
            {
                OpportunityId = opportunity.Id,
                OpportunityCode = opportunity.Code,
                PartnerId = partner?.Id ?? opportunity.PartnerId ?? 0,
                PartnerCode = partner?.Code ?? string.Empty,
                PartnerName = partner?.Name ?? string.Empty,
                PartnerStatus = partner?.Status,
                PartnerCreated = false,
                PartnerActivated = false,
                NeedDescription = effectiveNeed,
                NeedDescriptionLabel = LocalizedEnumExtensions.GetLocalizedDisplayLabel(effectiveNeed),
                SaasSubscriptionId = opportunity.SaasSubscriptionId,
                SaasProductId = subscription?.ProductId,
                SaasProductName = subscription?.ProductName,
                SaasCategoryId = subscription?.SaasCategoryId,
                SaasCategoryName = category?.Name,
                SaasSubscriptionCreated = false,
                SaasContractId = contract?.Id,
                Cost = opportunity.Cost,
                CostNote = opportunity.CostNote,
                FinalValue = opportunity.ExpectedValue,
                ClosedAt = opportunity.ClosedAt ?? newClosedAt
            }, MessageConstants.MessageResponse.Success);
        }, cancellationToken: cancellationToken);
}
