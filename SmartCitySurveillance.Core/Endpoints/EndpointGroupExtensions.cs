
namespace SmartCitySurveillance.Core.Endpoints;

public static class EndpointGroupExtensions
{
    public static RouteGroupBuilder AuthenticationGroup(this IEndpointRouteBuilder app) => 
        app.MapGroup("api/auth").WithTags("Authentication").WithDescription("API for Staff Authentication");

    public static RouteGroupBuilder CameraGroup(this IEndpointRouteBuilder app) =>
        app.MapGroup("api/cameras").WithTags("Camera").WithDescription("Camera APIs");

    public static RouteGroupBuilder FacilityGroup(this IEndpointRouteBuilder app) =>
        app.MapGroup("api/facilities").WithTags("Facility").WithDescription("Facility APIs");

    public static RouteGroupBuilder StaffGroup(this IEndpointRouteBuilder app) =>
        app.MapGroup("api/staffs").WithTags("Staff").WithDescription("Staff APIs");

    public static RouteGroupBuilder CameraStreamGroup(this IEndpointRouteBuilder app) =>
        app.MapGroup("api/cameras/stream").WithTags("CameraStream").WithDescription("Camera Streaming APIs");

    public static RouteGroupBuilder IncidentGroup(this IEndpointRouteBuilder app) =>
        app.MapGroup("api/incidents").WithTags("Incident").WithDescription("Incident APIs");
}
