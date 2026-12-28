using Application.Common.Models;
using Application.Handlers.Aop.DTOs;
using MediatR;

namespace Application.Handlers.Aop.Queries.GetAopLookups;

public sealed record GetAopLookupsQuery(int Year) : IRequest<AppResponse<AopLookupsResponse>>;
