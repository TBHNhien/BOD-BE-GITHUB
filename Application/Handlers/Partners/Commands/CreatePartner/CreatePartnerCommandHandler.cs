using System.Net;
using Application.Common.Constants;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.Partners.Commands.CreatePartner;

public class CreatePartnerCommandHandler(
    IPartnerRepository partnerRepository,
    IVietnamProvinceRepository provinceRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreatePartnerCommand, AppResponse>
{
    public Task<AppResponse> Handle(CreatePartnerCommand request, CancellationToken cancellationToken)
    {
        return unitOfWork.ExecuteWithCodeRetryAsync<Partner, AppResponse>(async ct =>
        {
            string resolvedName = request.Name;
            if (request.ProvinceId.HasValue)
            {
                var province = await provinceRepository.FirstOrDefaultAsync(
                    predicate: x => x.Id == request.ProvinceId.Value,
                    asNoTracking: true,
                    cancellationToken: ct);
                if (province == null)
                    return AppResponse.Fail(MessageConstants.Partner.ProvinceNotFound, statusCode: HttpStatusCode.BadRequest);

                if (request.IsDigitalTransformation)
                {
                    var duplicateProvince = await partnerRepository.AnyAsync(
                        x => x.IsDigitalTransformation && x.ProvinceId == request.ProvinceId.Value,
                        ct);
                    if (duplicateProvince)
                        return AppResponse.Fail(MessageConstants.Partner.DigitalTransformationProvinceAlreadyExists, statusCode: HttpStatusCode.Conflict);

                    resolvedName = province.Name;
                }
            }
            else if (request.IsDigitalTransformation)
            {
                return AppResponse.Fail(MessageConstants.Partner.DigitalTransformationProvinceRequired, statusCode: HttpStatusCode.BadRequest);
            }

            var code = await EntityCodeGenerator.GenerateAsync(resolvedName, "PARTNER", partnerRepository.CodeExistsAsync, ct);
            if (code == null)
                return AppResponse.Fail(MessageConstants.Partner.AlreadyExists, statusCode: HttpStatusCode.Conflict);

            var partner = new Partner { Code = code };
            request.ApplyTo(partner, resolvedName);
            partnerRepository.Add(partner);
            // Persist the generated ID before the unit of work flushes the updated audit logs.
            await partnerRepository.SaveChangesAsync(ct);
            return AppResponse.Success(MessageConstants.Partner.CreatedSuccessfully);
        }, cancellationToken: cancellationToken);
    }
}
