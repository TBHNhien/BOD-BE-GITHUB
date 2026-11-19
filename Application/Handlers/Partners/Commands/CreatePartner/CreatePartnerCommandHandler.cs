using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.Partners.Commands.CreatePartner;

public class CreatePartnerCommandHandler(IPartnerRepository partnerRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<CreatePartnerCommand, AppResponse>
{
    public async Task<AppResponse> Handle(CreatePartnerCommand request, CancellationToken cancellationToken)
    {
        if (await partnerRepository.CodeExistsAsync(request.Code, cancellationToken: cancellationToken))
            return AppResponse.Fail(MessageConstants.Partner.AlreadyExists, statusCode: HttpStatusCode.Conflict);

        var partner = new Partner();
        request.ApplyTo(partner);

        await unitOfWork.ExecuteInTransactionAsync(ct =>
        {
            partnerRepository.Add(partner);
            // Persist the generated ID before the unit of work flushes the updated audit logs.
            return partnerRepository.SaveChangesAsync(ct);
        }, cancellationToken: cancellationToken);

        return AppResponse.Success(MessageConstants.Partner.CreatedSuccessfully);
    }
}
