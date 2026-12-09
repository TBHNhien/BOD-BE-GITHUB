using Application.Common.Models;
using Application.Handlers.SaasCategories.DTOs;
using MediatR;

namespace Application.Handlers.SaasCategories.Queries.GetSaasCategories;

public record GetSaasCategoriesQuery(
    string? Q = null,
    bool? IsActive = null,
    ulong? ProductId = null)
    : IRequest<AppResponse<List<SaasCategoryResponse>>>;
