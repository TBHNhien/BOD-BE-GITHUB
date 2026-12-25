using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Partners.DTOs;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.Partners.Commands.CreatePartnerContact;

public class CreatePartnerContactCommandHandler(
    IPartnerRepository partnerRepository,
    IPartnerContactRepository contactRepository
) : IRequestHandler<CreatePartnerContactCommand, AppResponse<PartnerContactResponse>>
{
    public async Task<AppResponse<PartnerContactResponse>> Handle(
        CreatePartnerContactCommand request,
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

        var contact = new PartnerContact
        {
            PartnerId = request.PartnerId,
            Name = request.Name.Trim(),
            Title = TrimOptional(request.Title),
            Phone = TrimOptional(request.Phone),
            Email = TrimOptional(request.Email),
            Notes = TrimOptional(request.Notes)
        };

        contactRepository.Add(contact);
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

        return AppResponse<PartnerContactResponse>.Success(dto, statusCode: HttpStatusCode.Created);
    }

    private static string? TrimOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
