using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using MediatR;

namespace Application.Handlers.Partners.Commands.UpdatePartner;

public class UpdatePartnerCommandHandler(
    IPartnerRepository partnerRepository,
    IVietnamProvinceRepository provinceRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdatePartnerCommand, AppResponse>
{
    public Task<AppResponse> Handle(UpdatePartnerCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var partner = await partnerRepository.GetForUpdateAsync(request.Id, ct);
            if (partner == null)
                return AppResponse.Fail(MessageConstants.Partner.NotFound, statusCode: HttpStatusCode.NotFound);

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
                        x => x.Id != request.Id && x.IsDigitalTransformation && x.ProvinceId == request.ProvinceId.Value,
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

            request.ApplyTo(partner, resolvedName);
            return AppResponse.Success(MessageConstants.Partner.UpdatedSuccessfully);
        }, cancellationToken: cancellationToken);
}
