using Application.Common.Models;
using Application.Handlers.Industries.DTOs;
using MediatR;

namespace Application.Handlers.Industries.Commands.CreateIndustry;

public class CreateIndustryCommand : IndustryWriteRequest, IRequest<AppResponse>;
