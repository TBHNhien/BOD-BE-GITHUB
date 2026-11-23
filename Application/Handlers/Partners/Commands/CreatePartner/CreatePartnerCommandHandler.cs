using System.Net;
using Application.Common.Constants;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.Partners.Commands.CreatePartner;

public class CreatePartnerCommandHandler(IPartnerRepository partnerRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<CreatePartnerCommand, AppResponse>
{
    public Task<AppResponse> Handle(CreatePartnerCommand request, CancellationToken cancellationToken)
    {
        return unitOfWork.ExecuteWithCodeRetryAsync<Partner, AppResponse>(async ct =>
        {
            var code = await EntityCodeGenerator.GenerateAsync(request.Name, "PARTNER", partnerRepository.CodeExistsAsync, ct);
            if (code == null)
                return AppResponse.Fail(MessageConstants.Partner.AlreadyExists, statusCode: HttpStatusCode.Conflict);

            var partner = new Partner { Code = code };
            request.ApplyTo(partner);
            partnerRepository.Add(partner);
            // Persist the generated ID before the unit of work flushes the updated audit logs.
            await partnerRepository.SaveChangesAsync(ct);
            return AppResponse.Success(MessageConstants.Partner.CreatedSuccessfully);
        }, cancellationToken: cancellationToken);
    }
}
