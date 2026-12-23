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

        // Lead đã chuyển đổi: chỉ cho đổi Tên, bỏ qua phần FE gửi kèm.
        if (lead.Status == CrmLeadStatus.CONVERTED)
        {
            if (request.Name == null)
                return AppResponse.Fail(MessageConstants.Common.InvalidValue, statusCode: HttpStatusCode.BadRequest);

            lead.Name = request.Name;
            leadRepository.Update(lead);
            await SyncOpportunityNameAsync(lead.Id, request.Name, cancellationToken);
            await leadRepository.SaveChangesAsync(cancellationToken);
            return AppResponse.Success(MessageConstants.MessageResponse.Success);
        }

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

        List<ulong> resolvedIndustryIds;
        if (request.IndustryIds != null)
        {
            resolvedIndustryIds = request.IndustryIds.Distinct().ToList();
        }
        else if (request.IndustryId.HasValue)
        {
            resolvedIndustryIds = [request.IndustryId.Value];
        }
        else if (partner != null)
        {
            resolvedIndustryIds = await partnerRepository.GetIndustryIdsAsync(partner.Id, cancellationToken);
            if (resolvedIndustryIds.Count == 0 && partner.IndustryId.HasValue)
                resolvedIndustryIds = [partner.IndustryId.Value];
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
                return AppResponse.Fail(MessageConstants.Industry.NotFound, statusCode: HttpStatusCode.BadRequest);
        }

        ulong? primaryIndustryId = resolvedIndustryIds.Count > 0 ? resolvedIndustryIds[0] : null;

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
            lead.IndustryId = primaryIndustryId;
            lead.Priority = request.Priority;
            lead.Status = request.Status;
            lead.OwnerUserId = request.OwnerUserId;
            lead.PartnerId = partner?.Id;
            lead.Notes = request.Notes;

            leadRepository.Update(lead);
            await leadRepository.SyncIndustriesAsync(lead.Id, resolvedIndustryIds, ct);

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
                    await partnerRepository.SyncIndustriesAsync(partner.Id, resolvedIndustryIds, ct);
                }
            }

            await leadRepository.SaveChangesAsync(ct);
            return AppResponse.Success(MessageConstants.MessageResponse.Success);
        }, cancellationToken: cancellationToken);
    }

    // Lead và Opty dùng chung tên; Lead có nhiều Opty (chỉ tạo được qua API) thì mỗi Opty giữ tên riêng.
    private async Task SyncOpportunityNameAsync(ulong leadId, string name, CancellationToken cancellationToken)
    {
        var opportunity = await opportunityRepository.FirstOrDefaultAsync(
            predicate: o => o.LeadId == leadId,
            cancellationToken: cancellationToken);
        if (opportunity == null || opportunity.Name == name ||
            await opportunityRepository.AnyAsync(o => o.Id != opportunity.Id && o.LeadId == leadId, cancellationToken))
            return;

        opportunity.Name = name;
        opportunityRepository.Update(opportunity);
    }
}
