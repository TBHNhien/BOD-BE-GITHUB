using Application.Common.Models;
using Application.Handlers.Industries.DTOs;
using MediatR;

namespace Application.Handlers.Industries.Queries.GetIndustries;

public record GetIndustriesQuery : IRequest<AppResponse<List<IndustryLookupResponse>>>;
