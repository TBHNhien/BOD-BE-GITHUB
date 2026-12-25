using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Partners.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Partners.Queries.GetPartnerContacts;

public class GetPartnerContactsQueryHandler(
    IPartnerRepository partnerRepository,
    IPartnerContactRepository contactRepository
) : IRequestHandler<GetPartnerContactsQuery, AppResponse<List<PartnerContactResponse>>>
{
    public async Task<AppResponse<List<PartnerContactResponse>>> Handle(
        GetPartnerContactsQuery request,
        CancellationToken cancellationToken)
    {
        var partnerExists = await partnerRepository.AnyAsync(
            x => x.Id == request.PartnerId && (!request.CustomerOnly || x.IsCustomer),
            cancellationToken);

        if (!partnerExists)
        {
            return AppResponse<List<PartnerContactResponse>>.Fail(
                MessageConstants.Partner.NotFound,
                statusCode: HttpStatusCode.NotFound);
        }

        var contacts = await contactRepository.GetByPartnerIdAsync(request.PartnerId, cancellationToken);
        var items = contacts
            .Select(c => new PartnerContactResponse(
                c.Id, c.PartnerId, c.Name, c.Title, c.Phone, c.Email, c.Notes, c.CreatedAt, c.LastModifiedAt))
            .ToList();

        return AppResponse<List<PartnerContactResponse>>.Success(items);
    }
}
