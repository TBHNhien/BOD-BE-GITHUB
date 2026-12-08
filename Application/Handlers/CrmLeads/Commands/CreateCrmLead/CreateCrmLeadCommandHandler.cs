using System.Net;
using Application.Common.Constants;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.CrmLeads.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmLeads.Commands.CreateCrmLead;

public class CreateCrmLeadCommandHandler(
    ICrmLeadRepository leadRepository,
    IIndustryRepository industryRepository,
    IPartnerRepository partnerRepository,
    IUserRepository userRepository,
    ICurrentUserService currentUserService,
    IUnitOfWork unitOfWork
) : IRequestHandler<CreateCrmLeadCommand, AppResponse<CrmLeadCreatedResponse>>
{
    public async Task<AppResponse<CrmLeadCreatedResponse>> Handle(
        CreateCrmLeadCommand request,
        CancellationToken cancellationToken)
    {
        if (!request.PartnerId.HasValue || request.PartnerId.Value == 0)
        {
            return AppResponse<CrmLeadCreatedResponse>.Fail(
                MessageConstants.Crm.CustomerRequired,
                statusCode: HttpStatusCode.BadRequest);
        }

        var partner = await partnerRepository.FirstOrDefaultAsync(
            predicate: p => p.Id == request.PartnerId.Value && p.IsCustomer,
            asNoTracking: true,
            cancellationToken: cancellationToken);

        if (partner == null)
        {
            return AppResponse<CrmLeadCreatedResponse>.Fail(
                MessageConstants.Crm.CustomerInvalid,
                statusCode: HttpStatusCode.BadRequest);
        }

        var industryId = request.IndustryId ?? partner.IndustryId;
        if (request.IndustryId.HasValue &&
            !await industryRepository.AnyAsync(i => i.Id == request.IndustryId.Value, cancellationToken))
        {
            return AppResponse<CrmLeadCreatedResponse>.Fail(
                MessageConstants.Industry.NotFound,
                statusCode: HttpStatusCode.BadRequest);
        }

        var ownerUserId = request.OwnerUserId ?? partner.OwnerUserId ?? currentUserService.UserId;
        if (ownerUserId.HasValue &&
            !await userRepository.AnyAsync(u => u.Id == ownerUserId.Value, cancellationToken))
        {
            return AppResponse<CrmLeadCreatedResponse>.Fail(
                MessageConstants.User.NotFound,
                statusCode: HttpStatusCode.BadRequest);
        }

        var companyName = string.IsNullOrWhiteSpace(request.CompanyName)
            ? partner.Name
            : request.CompanyName;

        return await unitOfWork.ExecuteWithCodeRetryAsync<CrmLead, AppResponse<CrmLeadCreatedResponse>>(async ct =>
        {
            var code = await EntityCodeGenerator.GenerateAsync(
                "LD-" + companyName,
                "LEAD",
                leadRepository.CodeExistsAsync,
                ct);

            if (code == null)
            {
                return AppResponse<CrmLeadCreatedResponse>.Fail(
                    MessageConstants.Crm.LeadCodeConflict,
                    statusCode: HttpStatusCode.Conflict);
            }

            var lead = new CrmLead
            {
                Code = code,
                CompanyName = companyName,
                ContactName = request.ContactName ?? partner.ContactName,
                Email = request.Email ?? partner.Email,
                Phone = request.Phone ?? partner.Phone,
                Source = request.Source,
                NeedDescription = request.NeedDescription,
                IndustryId = industryId,
                Priority = request.Priority,
                Status = CrmLeadStatus.NEW,
                OwnerUserId = ownerUserId,
                PartnerId = partner.Id,
                Notes = request.Notes
            };

            leadRepository.Add(lead);
            await leadRepository.SaveChangesAsync(ct);

            return AppResponse<CrmLeadCreatedResponse>.Success(
                new CrmLeadCreatedResponse { Id = lead.Id, Code = lead.Code },
                MessageConstants.MessageResponse.Success);
        }, cancellationToken: cancellationToken);
    }
}
