using System.Net;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using MediatR;

namespace Application.Handlers.CrmCustomers.Commands.UpdateCrmCustomer;

public class UpdateCrmCustomerCommandHandler(
    IPartnerRepository partnerRepository,
    IIndustryRepository industryRepository,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork
) : IRequestHandler<UpdateCrmCustomerCommand, AppResponse>
{
    public Task<AppResponse> Handle(
        UpdateCrmCustomerCommand request,
        CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var customer = await partnerRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == request.Id && x.IsCustomer,
                cancellationToken: ct);

            if (customer == null)
                return AppResponse.Fail("Không tìm thấy khách hàng CRM.", statusCode: HttpStatusCode.NotFound);

            if (request.IndustryId.HasValue &&
                request.IndustryId != customer.IndustryId &&
                !await industryRepository.AnyAsync(x => x.Id == request.IndustryId.Value, ct))
            {
                return AppResponse.Fail("Lĩnh vực (IndustryId) không tồn tại.", statusCode: HttpStatusCode.BadRequest);
            }

            if (request.OwnerUserId.HasValue &&
                request.OwnerUserId != customer.OwnerUserId &&
                !await userRepository.AnyAsync(x => x.Id == request.OwnerUserId.Value, ct))
            {
                return AppResponse.Fail("Nhân sự phụ trách (OwnerUserId) không tồn tại.", statusCode: HttpStatusCode.BadRequest);
            }

            customer.Name = request.Name.Trim();
            if (!string.IsNullOrWhiteSpace(request.PartnerType))
                customer.PartnerType = request.PartnerType.Trim().ToUpperInvariant();
            customer.TaxCode = TrimOptional(request.TaxCode);
            customer.ContactName = TrimOptional(request.ContactName);
            customer.Email = TrimOptional(request.Email);
            customer.Phone = TrimOptional(request.Phone);
            customer.Address = TrimOptional(request.Address);
            customer.Notes = TrimOptional(request.Notes);
            customer.Status = request.Status.Trim().ToUpperInvariant();
            customer.OnboardedDate = request.OnboardedDate;
            customer.IndustryId = request.IndustryId;
            customer.OwnerUserId = request.OwnerUserId;

            return AppResponse.Success("Cập nhật khách hàng CRM thành công.");
        }, cancellationToken: cancellationToken);

    private static string? TrimOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
