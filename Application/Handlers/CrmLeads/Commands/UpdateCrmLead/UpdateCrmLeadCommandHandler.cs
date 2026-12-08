using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmLeads.Commands.UpdateCrmLead;

public class UpdateCrmLeadCommandHandler(
    ICrmLeadRepository leadRepository,
    IIndustryRepository industryRepository,
    IPartnerRepository partnerRepository,
    IUserRepository userRepository
) : IRequestHandler<UpdateCrmLeadCommand, AppResponse>
{
    public async Task<AppResponse> Handle(UpdateCrmLeadCommand request, CancellationToken cancellationToken)
    {
        var lead = await leadRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == request.Id,
            cancellationToken: cancellationToken);

        if (lead == null)
            return AppResponse.Fail(MessageConstants.Crm.LeadNotFound, statusCode: HttpStatusCode.NotFound);

        if (lead.Status == CrmLeadStatus.CONVERTED)
            return AppResponse.Fail(MessageConstants.Crm.LeadAlreadyConverted, statusCode: HttpStatusCode.Conflict);

        if (request.Status == CrmLeadStatus.CONVERTED)
            return AppResponse.Fail(MessageConstants.Crm.LeadUseConvertEndpoint, statusCode: HttpStatusCode.BadRequest);

        if (!request.PartnerId.HasValue || request.PartnerId.Value == 0)
            return AppResponse.Fail(MessageConstants.Crm.CustomerRequired, statusCode: HttpStatusCode.BadRequest);

        var partner = await partnerRepository.FirstOrDefaultAsync(
            predicate: p => p.Id == request.PartnerId.Value && p.IsCustomer,
            asNoTracking: true,
            cancellationToken: cancellationToken);

        if (partner == null)
            return AppResponse.Fail(MessageConstants.Crm.CustomerInvalid, statusCode: HttpStatusCode.BadRequest);

        if (request.IndustryId.HasValue &&
            !await industryRepository.AnyAsync(i => i.Id == request.IndustryId.Value, cancellationToken))
        {
            return AppResponse.Fail(MessageConstants.Industry.NotFound, statusCode: HttpStatusCode.BadRequest);
        }

        if (request.OwnerUserId.HasValue &&
            !await userRepository.AnyAsync(u => u.Id == request.OwnerUserId.Value, cancellationToken))
        {
            return AppResponse.Fail(MessageConstants.User.NotFound, statusCode: HttpStatusCode.BadRequest);
        }

        lead.CompanyName = string.IsNullOrWhiteSpace(request.CompanyName)
            ? partner.Name
            : request.CompanyName;
        lead.ContactName = request.ContactName ?? partner.ContactName;
        lead.Email = request.Email ?? partner.Email;
        lead.Phone = request.Phone ?? partner.Phone;
        lead.Source = request.Source;
        lead.NeedDescription = request.NeedDescription;
        lead.IndustryId = request.IndustryId ?? partner.IndustryId;
        lead.Priority = request.Priority;
        lead.Status = request.Status;
        lead.OwnerUserId = request.OwnerUserId;
        lead.PartnerId = partner.Id;
        lead.Notes = request.Notes;

        leadRepository.Update(lead);
        await leadRepository.SaveChangesAsync(cancellationToken);

        return AppResponse.Success(MessageConstants.MessageResponse.Success);
    }
}
