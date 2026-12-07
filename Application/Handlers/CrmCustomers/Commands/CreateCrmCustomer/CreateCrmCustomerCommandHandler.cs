using System.Net;
using Application.Common.Constants;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.CrmAnalytics.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.CrmCustomers.Commands.CreateCrmCustomer;

public class CreateCrmCustomerCommandHandler(
    IPartnerRepository partnerRepository,
    IIndustryRepository industryRepository,
    IVietnamProvinceRepository provinceRepository,
    IUserRepository userRepository,
    ICurrentUserService currentUserService,
    IDateTimeService dateTimeService,
    IUnitOfWork unitOfWork
) : IRequestHandler<CreateCrmCustomerCommand, AppResponse<CrmCustomerCreatedResponse>>
{
    public async Task<AppResponse<CrmCustomerCreatedResponse>> Handle(
        CreateCrmCustomerCommand request,
        CancellationToken cancellationToken)
    {
        var resolvedName = request.Name.Trim();
        if (request.ProvinceId.HasValue)
        {
            var province = await provinceRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == request.ProvinceId.Value,
                asNoTracking: true,
                cancellationToken: cancellationToken);
            if (province == null)
            {
                return AppResponse<CrmCustomerCreatedResponse>.Fail(
                    MessageConstants.Partner.ProvinceNotFound,
                    statusCode: HttpStatusCode.BadRequest);
            }

            if (request.IsDigitalTransformation)
            {
                var duplicateProvince = await partnerRepository.AnyAsync(
                    x => x.IsDigitalTransformation && x.ProvinceId == request.ProvinceId.Value,
                    cancellationToken);
                if (duplicateProvince)
                {
                    return AppResponse<CrmCustomerCreatedResponse>.Fail(
                        MessageConstants.Partner.DigitalTransformationProvinceAlreadyExists,
                        statusCode: HttpStatusCode.Conflict);
                }

                resolvedName = province.Name;
            }
        }
        else if (request.IsDigitalTransformation)
        {
            return AppResponse<CrmCustomerCreatedResponse>.Fail(
                MessageConstants.Partner.DigitalTransformationProvinceRequired,
                statusCode: HttpStatusCode.BadRequest);
        }

        if (request.IndustryId.HasValue &&
            !await industryRepository.AnyAsync(x => x.Id == request.IndustryId.Value, cancellationToken))
        {
            return AppResponse<CrmCustomerCreatedResponse>.Fail(
                MessageConstants.Industry.NotFound,
                statusCode: HttpStatusCode.BadRequest);
        }

        var ownerUserId = request.OwnerUserId ?? currentUserService.UserId;
        if (request.OwnerUserId.HasValue &&
            !await userRepository.AnyAsync(x => x.Id == request.OwnerUserId.Value, cancellationToken))
        {
            return AppResponse<CrmCustomerCreatedResponse>.Fail(
                MessageConstants.User.NotFound,
                statusCode: HttpStatusCode.BadRequest);
        }

        var onboardedDate = request.OnboardedDate ?? DateOnly.FromDateTime(dateTimeService.UtcNow);
        var partnerType = string.IsNullOrWhiteSpace(request.PartnerType)
            ? "CUSTOMER"
            : request.PartnerType.Trim().ToUpperInvariant();
        var status = string.IsNullOrWhiteSpace(request.Status)
            ? "ACTIVE"
            : request.Status.Trim().ToUpperInvariant();

        return await unitOfWork.ExecuteWithCodeRetryAsync<Partner, AppResponse<CrmCustomerCreatedResponse>>(async ct =>
        {
            var code = await EntityCodeGenerator.GenerateAsync(
                resolvedName,
                "CUST",
                partnerRepository.CodeExistsAsync,
                ct);

            if (code == null)
            {
                return AppResponse<CrmCustomerCreatedResponse>.Fail(
                    MessageConstants.Partner.AlreadyExists,
                    statusCode: HttpStatusCode.Conflict);
            }

            var customer = new Partner
            {
                Code = code,
                Name = resolvedName,
                PartnerType = partnerType,
                TaxCode = TrimOptional(request.TaxCode),
                ContactName = TrimOptional(request.ContactName),
                Email = TrimOptional(request.Email),
                Phone = TrimOptional(request.Phone),
                Address = TrimOptional(request.Address),
                Notes = TrimOptional(request.Notes),
                Status = status,
                IsCustomer = true,
                IsDigitalTransformation = request.IsDigitalTransformation,
                ProvinceId = request.ProvinceId,
                OnboardedDate = onboardedDate,
                IndustryId = request.IndustryId,
                OwnerUserId = ownerUserId
            };

            partnerRepository.Add(customer);
            await partnerRepository.SaveChangesAsync(ct);

            return AppResponse<CrmCustomerCreatedResponse>.Success(
                new CrmCustomerCreatedResponse { Id = customer.Id, Code = customer.Code },
                "Tạo khách hàng CRM thành công.");
        }, cancellationToken: cancellationToken);
    }

    private static string? TrimOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
