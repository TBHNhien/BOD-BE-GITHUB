using Application.Common.Models;
using Application.Handlers.SaasCategories.DTOs;
using MediatR;

namespace Application.Handlers.SaasCategories.Queries.GetSaasCategoryDetails;

public record GetSaasCategoryDetailsQuery(ulong Id)
    : IRequest<AppResponse<SaasCategoryResponse>>;
