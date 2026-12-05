using WebApi.Endpoints;

namespace WebApi.Extensions
{
    //This method will scan the assemblies for any class that implements IEndpoint and call its MapEndpoints method to register the endpoints
    public static class ModuleRegisterExtension
    {
        public static void MapEndpoints(this IEndpointRouteBuilder endpoint, params Type[] assemblies)
        {
            foreach (var assembly in assemblies)
            {
                assembly.Assembly.ExportedTypes
                    .Where(t => typeof(IEndpoint).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract)
                    .Select(Activator.CreateInstance)
                    .Cast<IEndpoint>()
                    .ToList()
                    .ForEach(instance => instance.MapEndpoints(endpoint));
            }

        }
        //This method will scan the assemblies for any class that implements IEndpoint and call its AddServices method to register the services
        public static void AddEndpointServices(this IServiceCollection service, params Type[] assemblies)
        {
            foreach (var assembly in assemblies)
            {
                assembly.Assembly.ExportedTypes
                    .Where(t => typeof(IEndpoint).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract)
                    .Select(Activator.CreateInstance)
                    .Cast<IEndpoint>()
                    .ToList()
                    .ForEach(instance => instance.AddServices(service));
            }

        }
    }
}
