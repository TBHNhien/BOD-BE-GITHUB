using System.Net;
using Application.Common.Constants;
using Application.Common.Localization;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using MediatR;

namespace Application.Handlers.CrmCustomers.Commands.UpdateCrmCustomer;

public class UpdateCrmCustomerCommandHandler(
    IPartnerRepository partnerRepository,
    IIndustryRepository industryRepository,
    IVietnamProvinceRepository provinceRepository,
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
                return AppResponse.Fail(MessageConstants.Partner.NotFound, statusCode: HttpStatusCode.NotFound);

            var codeChanged = request.Code != null && !string.Equals(request.Code, customer.Code, StringComparison.Ordinal);
            if (codeChanged && await partnerRepository.CodeExistsAsync(request.Code!, ct))
                return AppResponse.Fail(MessageConstants.Partner.AlreadyExists, statusCode: HttpStatusCode.Conflict);

            var resolvedName = request.Name.Trim();
            if (request.ProvinceId.HasValue)
            {
                var province = await provinceRepository.FirstOrDefaultAsync(
                    predicate: x => x.Id == request.ProvinceId.Value,
                    asNoTracking: true,
                    cancellationToken: ct);
                if (province == null)
                    return AppResponse.Fail(MessageConstants.Partner.ProvinceNotFound, statusCode: HttpStatusCode.BadRequest);
            }
            else if (request.IsDigitalTransformation)
            {
                return AppResponse.Fail(MessageConstants.Partner.DigitalTransformationProvinceRequired, statusCode: HttpStatusCode.BadRequest);
            }

            var resolvedIndustryIds = request.IndustryIds != null
                ? request.IndustryIds.Distinct().ToList()
                : (request.IndustryId.HasValue ? [request.IndustryId.Value] : new List<ulong>());

            if (resolvedIndustryIds.Count > 0)
            {
                var existingIndustryIds = await industryRepository.GetAllAsync(
                    selector: x => x.Id,
                    predicate: x => resolvedIndustryIds.Contains(x.Id),
                    asNoTracking: true,
                    cancellationToken: ct);
                if (existingIndustryIds.Count != resolvedIndustryIds.Count)
                    return AppResponse.Fail(MessageConstants.Industry.NotFound, statusCode: HttpStatusCode.BadRequest);
            }

            ulong? primaryIndustryId = resolvedIndustryIds.Count > 0 ? resolvedIndustryIds[0] : null;

            if (request.OwnerUserId.HasValue &&
                request.OwnerUserId != customer.OwnerUserId &&
                !await userRepository.AnyAsync(x => x.Id == request.OwnerUserId.Value, ct))
            {
                return AppResponse.Fail(MessageConstants.User.NotFound, statusCode: HttpStatusCode.BadRequest);
            }

            if (codeChanged)
                customer.Code = request.Code!;
            customer.Name = resolvedName;
            if (!string.IsNullOrWhiteSpace(request.PartnerType))
                customer.PartnerType = request.PartnerType.Trim().ToUpperInvariant();
            customer.TaxCode = TrimOptional(request.TaxCode);
            customer.RepresentativeName = TrimOptional(request.RepresentativeName);
            customer.Email = TrimOptional(request.Email);
            customer.Phone = TrimOptional(request.Phone);
            customer.Address = TrimOptional(request.Address);
            customer.Notes = TrimOptional(request.Notes);
            customer.Status = request.Status.Trim().ToUpperInvariant();
            customer.IsDigitalTransformation = request.IsDigitalTransformation;
            customer.ProvinceId = request.ProvinceId;
            customer.OnboardedDate = request.OnboardedDate;
            customer.IndustryId = primaryIndustryId;
            customer.OwnerUserId = request.OwnerUserId;

            await partnerRepository.SyncIndustriesAsync(customer.Id, resolvedIndustryIds, ct);

            return AppResponse.Success(L.Get("Crm_CustomerUpdatedSuccess"));
        }, cancellationToken: cancellationToken);

    private static string? TrimOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
