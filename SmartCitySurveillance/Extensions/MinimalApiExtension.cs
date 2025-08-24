using SmartCitySurveillance.Core.Endpoints;

namespace SmartCitySurveillance.Extensions;

public static class MinimalApiExtension
{
    public static void RegisterApplicationEndpoints(this IEndpointRouteBuilder app)
    {
        var endpointType = typeof(IEndpoint);

        var asm = AppDomain.CurrentDomain.GetAssemblies();
        var types = asm
            .SelectMany(x => x.GetTypes())
            .Where(type => endpointType.IsAssignableFrom(type) && type.IsClass && !type.IsAbstract);

        foreach (var type in types)
        {
            var instance = Activator.CreateInstance(type) as IEndpoint;
            instance!.ConfigureEndpoint(app);
        }
    }
}
