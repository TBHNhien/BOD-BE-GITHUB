using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Partners.Commands.UpdatePartner;

public class UpdatePartnerCommandHandler(IPartnerRepository partnerRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdatePartnerCommand, AppResponse>
{
    public Task<AppResponse> Handle(UpdatePartnerCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var partner = await partnerRepository.GetForUpdateAsync(request.Id, ct);
            if (partner == null)
                return AppResponse.Fail(MessageConstants.Partner.NotFound, statusCode: HttpStatusCode.NotFound);

            if (partner.Code != request.Code && await partnerRepository.CodeExistsAsync(request.Code, request.Id, ct))
                return AppResponse.Fail(MessageConstants.Partner.AlreadyExists, statusCode: HttpStatusCode.Conflict);

            request.ApplyTo(partner);
            return AppResponse.Success(MessageConstants.Partner.UpdatedSuccessfully);
        }, cancellationToken: cancellationToken);
}
