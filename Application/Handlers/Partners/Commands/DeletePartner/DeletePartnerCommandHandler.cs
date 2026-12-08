using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Partners.Commands.DeletePartner;

public class DeletePartnerCommandHandler(
    IPartnerRepository partnerRepository,
    IProjectRepository projectRepository,
    ISaasSubscriptionRepository saasSubscriptionRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DeletePartnerCommand, AppResponse>
{
    public Task<AppResponse> Handle(DeletePartnerCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var partner = await partnerRepository.GetForUpdateAsync(request.Id, ct);
            if (partner == null)
                return AppResponse.Fail(MessageConstants.Partner.NotFound, statusCode: HttpStatusCode.NotFound);

            if (await projectRepository.AnyAsync(p => p.CustomerPartnerId == partner.Id, ct) ||
                await saasSubscriptionRepository.AnyAsync(s => s.PartnerId == partner.Id, ct))
                return AppResponse.Fail(MessageConstants.Partner.PrimaryCustomerInUse, statusCode: HttpStatusCode.Conflict);

            partnerRepository.Remove(partner);
            return AppResponse.Success(MessageConstants.Partner.DeletedSuccessfully);
        }, cancellationToken: cancellationToken);
}
