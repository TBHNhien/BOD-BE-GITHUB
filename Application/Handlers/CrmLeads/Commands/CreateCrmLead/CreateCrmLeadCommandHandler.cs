using System.Net;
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
        if (request.IndustryId.HasValue &&
            !await industryRepository.AnyAsync(i => i.Id == request.IndustryId.Value, cancellationToken))
        {
            return AppResponse<CrmLeadCreatedResponse>.Fail(
                "Lĩnh vực (IndustryId) không tồn tại.",
                statusCode: HttpStatusCode.BadRequest);
        }

        if (request.PartnerId.HasValue &&
            !await partnerRepository.AnyAsync(p => p.Id == request.PartnerId.Value, cancellationToken))
        {
            return AppResponse<CrmLeadCreatedResponse>.Fail(
                "Đối tác/Khách hàng (PartnerId) không tồn tại.",
                statusCode: HttpStatusCode.BadRequest);
        }

        var ownerUserId = request.OwnerUserId ?? currentUserService.UserId;
        if (ownerUserId.HasValue &&
            !await userRepository.AnyAsync(u => u.Id == ownerUserId.Value, cancellationToken))
        {
            return AppResponse<CrmLeadCreatedResponse>.Fail(
                "Người phụ trách (OwnerUserId) không tồn tại.",
                statusCode: HttpStatusCode.BadRequest);
        }

        if (!request.AllowDuplicate)
        {
            var normalizedCompany = request.CompanyName.ToLowerInvariant();
            var normalizedEmail = request.Email?.ToLowerInvariant();

            var duplicateExists = await leadRepository.AnyAsync(
                x => x.Status != CrmLeadStatus.DISQUALIFIED &&
                     (x.CompanyName.ToLower() == normalizedCompany ||
                      (normalizedEmail != null && x.Email != null && x.Email.ToLower() == normalizedEmail)),
                cancellationToken);

            if (duplicateExists)
            {
                return AppResponse<CrmLeadCreatedResponse>.Fail(
                    "Lead đã tồn tại theo tên doanh nghiệp hoặc email. Đặt allowDuplicate = true nếu vẫn muốn tạo.",
                    statusCode: HttpStatusCode.Conflict);
            }
        }

        return await unitOfWork.ExecuteWithCodeRetryAsync<CrmLead, AppResponse<CrmLeadCreatedResponse>>(async ct =>
        {
            var code = await EntityCodeGenerator.GenerateAsync(
                "LD-" + request.CompanyName,
                "LEAD",
                leadRepository.CodeExistsAsync,
                ct);

            if (code == null)
            {
                return AppResponse<CrmLeadCreatedResponse>.Fail(
                    "Không thể sinh mã Lead duy nhất.",
                    statusCode: HttpStatusCode.Conflict);
            }

            var lead = new CrmLead
            {
                Code = code,
                CompanyName = request.CompanyName,
                ContactName = request.ContactName,
                Email = request.Email,
                Phone = request.Phone,
                Source = request.Source,
                NeedDescription = request.NeedDescription,
                IndustryId = request.IndustryId,
                Priority = request.Priority,
                Status = CrmLeadStatus.NEW,
                OwnerUserId = ownerUserId,
                PartnerId = request.PartnerId,
                Notes = request.Notes
            };

            leadRepository.Add(lead);
            await leadRepository.SaveChangesAsync(ct);

            return AppResponse<CrmLeadCreatedResponse>.Success(
                new CrmLeadCreatedResponse { Id = lead.Id, Code = lead.Code },
                "Tạo Lead thành công.");
        }, cancellationToken: cancellationToken);
    }
}
