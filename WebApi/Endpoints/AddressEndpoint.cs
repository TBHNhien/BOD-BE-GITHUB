using Application.Handlers.Addresses.Queries.AddressesV2;
using Infrastructure.Paginate;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class AddressEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/provinces")
            .WithTags("Addresses");

        group.MapGet("", GetAllVietnamNewProvincesAsync)
            .WithName("GetVietnamNewProvinces")
            .WithSummary("Get new provinces")
            .WithDescription("Get all Vietnam provinces from the new address source.")
            .Produces<Paginate<GetVietnamNewProvincesResponse>>(StatusCodes.Status200OK);

        group.MapGet("/{provinceId}/wards", GetAllVietnamNewWardsAsync)
            .WithName("GetVietnamNewWards") 
            .WithSummary("Get wards by province ID")
            .WithDescription("Get all wards for a given province ID from the new address source.")
            .Produces<Paginate<GetVietnamNewWardsResponse>>(StatusCodes.Status200OK);

        return endpoint;
    }

    private static async Task<IResult> GetAllVietnamNewProvincesAsync([AsParameters] GetVietnamNewProvincesRequest request, IMediator mediator)
    {
        var response = await mediator.Send(request);
        return response.ToResult();
    }

    private static async Task<IResult> GetAllVietnamNewWardsAsync([FromRoute] ulong provinceId, [AsParameters] GetVietnamNewWardsRequest request, IMediator mediator)
    {
        request.ProvinceId = provinceId;
        var response = await mediator.Send(request);
        return response.ToResult();
    }
}
