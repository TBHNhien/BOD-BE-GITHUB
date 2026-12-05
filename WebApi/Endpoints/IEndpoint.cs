namespace WebApi.Endpoints
{
    public interface IEndpoint
    {
        IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint);
        IServiceCollection AddServices(IServiceCollection service);
    }
}
