using System.Net;
using Application.Common.Constants;
using Application.Common.Helpers;
using Application.Common.Localization;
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
        }
        else if (request.IsDigitalTransformation)
        {
            return AppResponse<CrmCustomerCreatedResponse>.Fail(
                MessageConstants.Partner.DigitalTransformationProvinceRequired,
                statusCode: HttpStatusCode.BadRequest);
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
                cancellationToken: cancellationToken);
            if (existingIndustryIds.Count != resolvedIndustryIds.Count)
            {
                return AppResponse<CrmCustomerCreatedResponse>.Fail(
                    MessageConstants.Industry.NotFound,
                    statusCode: HttpStatusCode.BadRequest);
            }
        }

        ulong? primaryIndustryId = resolvedIndustryIds.Count > 0 ? resolvedIndustryIds[0] : null;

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
                RepresentativeName = TrimOptional(request.RepresentativeName),
                Email = TrimOptional(request.Email),
                Phone = TrimOptional(request.Phone),
                Address = TrimOptional(request.Address),
                Notes = TrimOptional(request.Notes),
                Status = status,
                IsCustomer = true,
                IsDigitalTransformation = request.IsDigitalTransformation,
                ProvinceId = request.ProvinceId,
                OnboardedDate = onboardedDate,
                IndustryId = primaryIndustryId,
                OwnerUserId = ownerUserId
            };

            partnerRepository.Add(customer);
            await partnerRepository.SaveChangesAsync(ct);

            if (resolvedIndustryIds.Count > 0)
            {
                await partnerRepository.SyncIndustriesAsync(customer.Id, resolvedIndustryIds, ct);
                await partnerRepository.SaveChangesAsync(ct);
            }

            return AppResponse<CrmCustomerCreatedResponse>.Success(
                new CrmCustomerCreatedResponse { Id = customer.Id, Code = customer.Code },
                L.Get("Crm_CustomerCreatedSuccess"));
        }, cancellationToken: cancellationToken);
    }

    private static string? TrimOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
