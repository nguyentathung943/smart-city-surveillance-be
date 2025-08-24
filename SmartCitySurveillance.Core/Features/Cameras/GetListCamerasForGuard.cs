using SmartCitySurveillance.Models.Cameras;

namespace SmartCitySurveillance.Core.Features.Cameras;

/// <summary>
/// Get list Cameras for Security Guard
/// </summary>
public class GetListCamerasForGuard
{
    public class Endpoint : IEndpoint
    {
        public Task ConfigureEndpoint(IEndpointRouteBuilder app)
        {
            var group = app.CameraGroup();

            group.MapGet("GetList/Guard", GetListCamerasForGuardAsync)
                .WithSummary("Get list Cameras for Security Guard")
                .RequireAuthorization(p => p.RequireRole(nameof(UserRole.SecurityGuard)));

            return Task.CompletedTask;
        }

        public async Task<IResult> GetListCamerasForGuardAsync(ISender sender)
        {
            var response = await sender.Send(new Request());

            var problemDetails = new ProblemDetails
            {
                Title = "Bad Request",
                Status = StatusCodes.Status400BadRequest,
                Detail = response.FirstError.Description
            };

            return response.IsError ? Results.BadRequest(problemDetails) : Results.Ok(response.Value);
        }
    }

    public class Request() : IRequest<ErrorOr<IEnumerable<CameraDTO>>>
    {
    };

    public sealed class Handler(
        ApplicationDBContext dbContext,
        ICurrentStaffService currentStaff
    ) : IRequestHandler<Request, ErrorOr<IEnumerable<CameraDTO>>>
    {
        public async Task<ErrorOr<IEnumerable<CameraDTO>>> Handle(Request request, CancellationToken cancellationToken)
        {
            var staffId = currentStaff.StaffId.GetValueOrDefault(0);

            var cameras = await dbContext.StaffCameras
                .AsNoTracking()
                .Where(sc => sc.StaffId == staffId)
                .OrderBy(c => c.Camera.Name)
                .Select(sc => sc.Camera.ToCameraDTO())
                .ToListAsync(cancellationToken);

            return cameras;
        }
    }
}
