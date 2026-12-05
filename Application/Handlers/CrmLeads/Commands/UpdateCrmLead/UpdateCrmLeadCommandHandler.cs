using System.Net;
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
            return AppResponse.Fail("Không tìm thấy Lead.", statusCode: HttpStatusCode.NotFound);

        if (lead.Status == CrmLeadStatus.CONVERTED)
            return AppResponse.Fail("Lead đã chuyển đổi thành Opportunity, không thể chỉnh sửa.", statusCode: HttpStatusCode.Conflict);

        if (request.Status == CrmLeadStatus.CONVERTED)
            return AppResponse.Fail("Sử dụng endpoint /convert để chuyển Lead sang Opportunity.", statusCode: HttpStatusCode.BadRequest);

        if (request.IndustryId.HasValue &&
            !await industryRepository.AnyAsync(i => i.Id == request.IndustryId.Value, cancellationToken))
        {
            return AppResponse.Fail("Lĩnh vực (IndustryId) không tồn tại.", statusCode: HttpStatusCode.BadRequest);
        }

        if (request.PartnerId.HasValue &&
            !await partnerRepository.AnyAsync(p => p.Id == request.PartnerId.Value, cancellationToken))
        {
            return AppResponse.Fail("Đối tác/Khách hàng (PartnerId) không tồn tại.", statusCode: HttpStatusCode.BadRequest);
        }

        if (request.OwnerUserId.HasValue &&
            !await userRepository.AnyAsync(u => u.Id == request.OwnerUserId.Value, cancellationToken))
        {
            return AppResponse.Fail("Người phụ trách (OwnerUserId) không tồn tại.", statusCode: HttpStatusCode.BadRequest);
        }

        lead.CompanyName = request.CompanyName;
        lead.ContactName = request.ContactName;
        lead.Email = request.Email;
        lead.Phone = request.Phone;
        lead.Source = request.Source;
        lead.NeedDescription = request.NeedDescription;
        lead.IndustryId = request.IndustryId;
        lead.Priority = request.Priority;
        lead.Status = request.Status;
        lead.OwnerUserId = request.OwnerUserId;
        lead.PartnerId = request.PartnerId;
        lead.Notes = request.Notes;

        leadRepository.Update(lead);
        await leadRepository.SaveChangesAsync(cancellationToken);

        return AppResponse.Success("Cập nhật Lead thành công.");
    }
}
