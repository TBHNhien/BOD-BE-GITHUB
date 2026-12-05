using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using MediatR;

namespace Application.Handlers.Products.Queries.GetProductLookups;

public class GetProductLookupsQuery : IRequest<AppResponse<ProductLookupsResponse>>;
