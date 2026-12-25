using System.Net;
using Application.Common.Constants;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.CrmLeads.DTOs;
using Application.Handlers.CrmOpportunities.Commands.UpdateCrmOpportunityDates;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Entities.System;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmLeads.Commands.CreateCrmLead;

public class CreateCrmLeadCommandHandler(
    ICrmLeadRepository leadRepository,
    IIndustryRepository industryRepository,
    IPartnerRepository partnerRepository,
    IPartnerContactRepository partnerContactRepository,
    IVietnamProvinceRepository provinceRepository,
    IUserRepository userRepository,
    ICurrentUserService currentUserService,
    IUnitOfWork unitOfWork
) : IRequestHandler<CreateCrmLeadCommand, AppResponse<CrmLeadCreatedResponse>>
{
    public async Task<AppResponse<CrmLeadCreatedResponse>> Handle(
        CreateCrmLeadCommand request,
        CancellationToken cancellationToken)
    {
        var normalizedNeed = CrmLeadNeedTypeExtensions.Normalize(request.NeedDescription);
        var isDigitalTransformationLead = normalizedNeed == nameof(CrmLeadNeedType.DIGITAL_TRANSFORMATION);

        Partner? existingPartner = null;
        if (request.PartnerId.HasValue)
        {
            existingPartner = await partnerRepository.FirstOrDefaultAsync(
                predicate: p => p.Id == request.PartnerId.Value && p.IsCustomer,
                asNoTracking: true,
                cancellationToken: cancellationToken);

            if (existingPartner == null)
            {
                return AppResponse<CrmLeadCreatedResponse>.Fail(
                    MessageConstants.Crm.CustomerInvalid,
                    statusCode: HttpStatusCode.BadRequest);
            }
        }

        VietnamProvince? province = null;
        if (!request.PartnerId.HasValue && request.ProvinceId.HasValue)
        {
            province = await provinceRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == request.ProvinceId.Value,
                asNoTracking: true,
                cancellationToken: cancellationToken);

            if (province == null)
            {
                return AppResponse<CrmLeadCreatedResponse>.Fail(
                    MessageConstants.Partner.ProvinceNotFound,
                    statusCode: HttpStatusCode.BadRequest);
            }
        }

        List<ulong> resolvedIndustryIds;
        if (request.IndustryIds != null)
        {
            resolvedIndustryIds = request.IndustryIds.Distinct().ToList();
        }
        else if (request.IndustryId.HasValue)
        {
            resolvedIndustryIds = [request.IndustryId.Value];
        }
        else if (existingPartner != null)
        {
            resolvedIndustryIds = await partnerRepository.GetIndustryIdsAsync(existingPartner.Id, cancellationToken);
            if (resolvedIndustryIds.Count == 0 && existingPartner.IndustryId.HasValue)
                resolvedIndustryIds = [existingPartner.IndustryId.Value];
        }
        else
        {
            resolvedIndustryIds = [];
        }

        if (resolvedIndustryIds.Count > 0)
        {
            var existingIndustryIds = await industryRepository.GetAllAsync(
                selector: i => i.Id,
                predicate: i => resolvedIndustryIds.Contains(i.Id),
                asNoTracking: true,
                cancellationToken: cancellationToken);
            if (existingIndustryIds.Count != resolvedIndustryIds.Count)
            {
                return AppResponse<CrmLeadCreatedResponse>.Fail(
                    MessageConstants.Industry.NotFound,
                    statusCode: HttpStatusCode.BadRequest);
            }
        }

        ulong? industryId = resolvedIndustryIds.Count > 0 ? resolvedIndustryIds[0] : null;

        var ownerUserId = request.OwnerUserId ?? existingPartner?.OwnerUserId ?? currentUserService.UserId;
        if (ownerUserId.HasValue &&
            !await userRepository.AnyAsync(u => u.Id == ownerUserId.Value, cancellationToken))
        {
            return AppResponse<CrmLeadCreatedResponse>.Fail(
                MessageConstants.User.NotFound,
                statusCode: HttpStatusCode.BadRequest);
        }

        var createDtPartner = existingPartner == null && isDigitalTransformationLead && province != null;
        var companyName = existingPartner != null
            ? (string.IsNullOrWhiteSpace(request.CompanyName) ? existingPartner.Name : request.CompanyName)
            : (createDtPartner ? province!.Name : request.CompanyName);

        if (string.IsNullOrWhiteSpace(companyName))
        {
            return AppResponse<CrmLeadCreatedResponse>.Fail(
                MessageConstants.Crm.CompanyNameRequired,
                statusCode: HttpStatusCode.BadRequest);
        }

        return await unitOfWork.ExecuteWithCodeRetryAsync<CrmLead, AppResponse<CrmLeadCreatedResponse>>(async ct =>
        {
            ulong partnerId;
            string partnerCode;
            string partnerName;
            string partnerStatus;
            var partnerCreated = false;

            if (existingPartner != null)
            {
                partnerId = existingPartner.Id;
                partnerCode = existingPartner.Code;
                partnerName = existingPartner.Name;
                partnerStatus = existingPartner.Status;
            }
            else
            {
                var generatedPartnerCode = await EntityCodeGenerator.GenerateAsync(
                    companyName,
                    "CUST",
                    partnerRepository.CodeExistsAsync,
                    ct);

                if (generatedPartnerCode == null)
                {
                    return AppResponse<CrmLeadCreatedResponse>.Fail(
                        MessageConstants.Partner.AlreadyExists,
                        statusCode: HttpStatusCode.Conflict);
                }

                var draftPartner = new Partner
                {
                    Code = generatedPartnerCode,
                    Name = companyName,
                    PartnerType = createDtPartner ? "GOVERNMENT" : "CUSTOMER",
                    Email = request.Email,
                    Phone = request.Phone,
                    Notes = request.Notes,
                    Status = "DRAFT",
                    IsCustomer = true,
                    IsDigitalTransformation = createDtPartner,
                    ProvinceId = province?.Id,
                    OnboardedDate = null,
                    IndustryId = industryId,
                    OwnerUserId = ownerUserId
                };

                partnerRepository.Add(draftPartner);
                await partnerRepository.SaveChangesAsync(ct);

                if (resolvedIndustryIds.Count > 0)
                {
                    await partnerRepository.SyncIndustriesAsync(draftPartner.Id, resolvedIndustryIds, ct);
                    await partnerRepository.SaveChangesAsync(ct);
                }

                if (!string.IsNullOrWhiteSpace(request.ContactName))
                {
                    partnerContactRepository.Add(new PartnerContact
                    {
                        PartnerId = draftPartner.Id,
                        Name = request.ContactName.Trim(),
                        Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim(),
                        Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim()
                    });
                    await partnerContactRepository.SaveChangesAsync(ct);
                }

                partnerId = draftPartner.Id;
                partnerCode = draftPartner.Code;
                partnerName = draftPartner.Name;
                partnerStatus = draftPartner.Status;
                partnerCreated = true;
            }

            var leadCode = await EntityCodeGenerator.GenerateAsync(
                "LD-" + companyName,
                "LEAD",
                leadRepository.CodeExistsAsync,
                ct);

            if (leadCode == null)
            {
                return AppResponse<CrmLeadCreatedResponse>.Fail(
                    MessageConstants.Crm.LeadCodeConflict,
                    statusCode: HttpStatusCode.Conflict);
            }

            var lead = new CrmLead
            {
                Code = leadCode,
                Name = request.Name,
                CompanyName = companyName,
                ContactName = request.ContactName ?? existingPartner?.RepresentativeName,
                Email = request.Email ?? existingPartner?.Email,
                Phone = request.Phone ?? existingPartner?.Phone,
                Source = request.Source,
                NeedDescription = normalizedNeed ?? string.Empty,
                IndustryId = industryId,
                Priority = request.Priority,
                Status = CrmLeadStatus.NEW,
                OwnerUserId = ownerUserId,
                PartnerId = partnerId,
                Notes = request.Notes
            };

            leadRepository.Add(lead);
            await leadRepository.SaveChangesAsync(ct);

            if (resolvedIndustryIds.Count > 0)
            {
                await leadRepository.SyncIndustriesAsync(lead.Id, resolvedIndustryIds, ct);
                await leadRepository.SaveChangesAsync(ct);
            }

            if (request.CreatedAt.HasValue)
            {
                lead.CreatedAt = UpdateCrmOpportunityDatesCommandHandler.NormalizeToUtc(request.CreatedAt.Value);
                leadRepository.Update(lead);
                await leadRepository.SaveChangesAsync(ct);
            }

            return AppResponse<CrmLeadCreatedResponse>.Success(
                new CrmLeadCreatedResponse
                {
                    Id = lead.Id,
                    Code = lead.Code,
                    Name = lead.Name,
                    PartnerId = partnerId,
                    PartnerCode = partnerCode,
                    PartnerName = partnerName,
                    PartnerStatus = partnerStatus,
                    PartnerCreated = partnerCreated
                },
                MessageConstants.MessageResponse.Success);
        }, cancellationToken: cancellationToken);
    }
}
