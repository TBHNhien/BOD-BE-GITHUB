using System.Net;
using Application.Common.Constants;
using Application.Common.Localization;
using Application.Common.Models;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Partners.Commands.DeletePartnerContact;

public class DeletePartnerContactCommandHandler(
    IPartnerRepository partnerRepository,
    IPartnerContactRepository contactRepository
) : IRequestHandler<DeletePartnerContactCommand, AppResponse>
{
    public async Task<AppResponse> Handle(
        DeletePartnerContactCommand request,
        CancellationToken cancellationToken)
    {
        var partnerExists = await partnerRepository.AnyAsync(
            x => x.Id == request.PartnerId && (!request.CustomerOnly || x.IsCustomer),
            cancellationToken);

        if (!partnerExists)
        {
            return AppResponse.Fail(
                MessageConstants.Partner.NotFound,
                statusCode: HttpStatusCode.NotFound);
        }

        var contact = await contactRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == request.ContactId && x.PartnerId == request.PartnerId,
            cancellationToken: cancellationToken);

        if (contact == null)
        {
            return AppResponse.Fail(
                L.Get("PartnerContact_NotFound"),
                statusCode: HttpStatusCode.NotFound);
        }

        contactRepository.Remove(contact);
        await contactRepository.SaveChangesAsync(cancellationToken);

        return AppResponse.Success(L.Get("PartnerContact_DeletedSuccess"));
    }
}
