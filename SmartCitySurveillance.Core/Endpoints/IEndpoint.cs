
namespace SmartCitySurveillance.Core.Endpoints;

public interface IEndpoint
{
    public Task ConfigureEndpoint(IEndpointRouteBuilder app);
}
