using System.Net;
using Application.Common.Constants;
using Application.Common.Localization;
using Application.Common.Models;
using Application.Handlers.Partners.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Partners.Commands.UpdatePartnerContact;

public class UpdatePartnerContactCommandHandler(
    IPartnerRepository partnerRepository,
    IPartnerContactRepository contactRepository
) : IRequestHandler<UpdatePartnerContactCommand, AppResponse<PartnerContactResponse>>
{
    public async Task<AppResponse<PartnerContactResponse>> Handle(
        UpdatePartnerContactCommand request,
        CancellationToken cancellationToken)
    {
        var partnerExists = await partnerRepository.AnyAsync(
            x => x.Id == request.PartnerId && (!request.CustomerOnly || x.IsCustomer),
            cancellationToken);

        if (!partnerExists)
        {
            return AppResponse<PartnerContactResponse>.Fail(
                MessageConstants.Partner.NotFound,
                statusCode: HttpStatusCode.NotFound);
        }

        var contact = await contactRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == request.ContactId && x.PartnerId == request.PartnerId,
            cancellationToken: cancellationToken);

        if (contact == null)
        {
            return AppResponse<PartnerContactResponse>.Fail(
                L.Get("PartnerContact_NotFound"),
                statusCode: HttpStatusCode.NotFound);
        }

        contact.Name = request.Name.Trim();
        contact.Title = TrimOptional(request.Title);
        contact.Phone = TrimOptional(request.Phone);
        contact.Email = TrimOptional(request.Email);
        contact.Notes = TrimOptional(request.Notes);

        contactRepository.Update(contact);
        await contactRepository.SaveChangesAsync(cancellationToken);

        var dto = new PartnerContactResponse(
            contact.Id,
            contact.PartnerId,
            contact.Name,
            contact.Title,
            contact.Phone,
            contact.Email,
            contact.Notes,
            contact.CreatedAt,
            contact.LastModifiedAt);

        return AppResponse<PartnerContactResponse>.Success(dto);
    }

    private static string? TrimOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
