using Application.Common.Models;
using Application.Handlers.Partners.DTOs;
using MediatR;

namespace Application.Handlers.Partners.Commands.CreatePartner;

public class CreatePartnerCommand : PartnerWriteRequest, IRequest<AppResponse>;
