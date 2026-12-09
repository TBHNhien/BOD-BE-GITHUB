using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmLeads.Commands.UpdateCrmLead;

public class UpdateCrmLeadCommandHandler(
    ICrmLeadRepository leadRepository,
    ICrmOpportunityRepository opportunityRepository,
    IProjectRepository projectRepository,
    IIndustryRepository industryRepository,
    IPartnerRepository partnerRepository,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork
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

        var targetPartnerId = request.PartnerId ?? lead.PartnerId;
        Partner? partner = null;
        if (targetPartnerId.HasValue)
        {
            partner = await partnerRepository.FirstOrDefaultAsync(
                predicate: p => p.Id == targetPartnerId.Value && p.IsCustomer,
                cancellationToken: cancellationToken);

            if (partner == null)
                return AppResponse.Fail(MessageConstants.Crm.CustomerInvalid, statusCode: HttpStatusCode.BadRequest);
        }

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

        var resolvedCompanyName = string.IsNullOrWhiteSpace(request.CompanyName)
            ? (partner?.Name ?? lead.CompanyName)
            : request.CompanyName;

        if (string.IsNullOrWhiteSpace(resolvedCompanyName))
            return AppResponse.Fail(MessageConstants.Crm.CompanyNameRequired, statusCode: HttpStatusCode.BadRequest);

        var normalizedNeed = CrmLeadNeedTypeExtensions.Normalize(request.NeedDescription);

        return await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            lead.Name = request.Name;
            lead.CompanyName = resolvedCompanyName;
            lead.ContactName = request.ContactName ?? partner?.ContactName;
            lead.Email = request.Email ?? partner?.Email;
            lead.Phone = request.Phone ?? partner?.Phone;
            lead.Source = request.Source;
            lead.NeedDescription = normalizedNeed ?? string.Empty;
            lead.IndustryId = request.IndustryId ?? partner?.IndustryId;
            lead.Priority = request.Priority;
            lead.Status = request.Status;
            lead.OwnerUserId = request.OwnerUserId;
            lead.PartnerId = partner?.Id;
            lead.Notes = request.Notes;

            leadRepository.Update(lead);

            // Keep an exclusive DRAFT customer in sync with Lead edits.
            if (partner != null && string.Equals(partner.Status, "DRAFT", StringComparison.OrdinalIgnoreCase))
            {
                var sharedElsewhere =
                    await leadRepository.AnyAsync(x => x.Id != lead.Id && x.PartnerId == partner.Id, ct) ||
                    await opportunityRepository.AnyAsync(o => o.PartnerId == partner.Id, ct) ||
                    await projectRepository.AnyAsync(p => p.CustomerPartnerId == partner.Id, ct);

                if (!sharedElsewhere)
                {
                    if (!partner.IsDigitalTransformation)
                        partner.Name = resolvedCompanyName;
                    partner.ContactName = lead.ContactName;
                    partner.Email = lead.Email;
                    partner.Phone = lead.Phone;
                    partner.IndustryId = lead.IndustryId;
                    partner.OwnerUserId = lead.OwnerUserId;
                    partnerRepository.Update(partner);
                }
            }

            await leadRepository.SaveChangesAsync(ct);
            return AppResponse.Success(MessageConstants.MessageResponse.Success);
        }, cancellationToken: cancellationToken);
    }
}
