using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Industries.DTOs;
using Application.Handlers.Industries.Queries.GetIndustries;
using MediatR;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class IndustryEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        endpoint.MapGet("/api/industries", GetIndustriesAsync)
            .RequireAuthorization(Permissions.Product.ReadAll)
            .WithTags("Industries")
            .WithName("Industry.GetIndustries")
            .WithSummary("Get shared industry options")
            .WithDescription("Return all industries, including inactive ones, ordered by name then ID. No pagination or search.")
            .Produces<AppResponse<List<IndustryLookupResponse>>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);
        return endpoint;
    }

    private static async Task<IResult> GetIndustriesAsync(IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(new GetIndustriesQuery(), cancellationToken)).ToResult();
}
