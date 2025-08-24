
using SmartCitySurveillance.Models.Cameras;

namespace SmartCitySurveillance.Core.Features.Cameras;

/// <summary>
/// Get list Cameras by Facility for Ops Staff
/// </summary>
public class GetListCamerasByFacilityId
{
    public class Endpoint : IEndpoint
    {
        public Task ConfigureEndpoint(IEndpointRouteBuilder app)
        {
            var group = app.CameraGroup();

            group.MapGet("GetList/{facilityId:int}", GetListCameraByFacilityIdAsync)
                .WithSummary("Get list Cameras by Facility for Ops Staff")
                .RequireAuthorization(p => p.RequireRole(nameof(UserRole.Operator)));

            return Task.CompletedTask;
        }

        public async Task<IResult> GetListCameraByFacilityIdAsync([FromRoute] int facilityId, ISender sender)
        {
            var response = await sender.Send(new Request(facilityId));

            var problemDetails = new ProblemDetails
            {
                Title = "Bad Request",
                Status = StatusCodes.Status400BadRequest,
                Detail = response.FirstError.Description
            };

            return response.IsError ? Results.BadRequest(problemDetails) : Results.Ok(response.Value);
        }
    }

    public class Request(int FacilityId) : IRequest<ErrorOr<IEnumerable<CameraDTO>>> 
    {
        public int FacilityId { get; } = FacilityId;
    };

    public sealed class Handler(
        ApplicationDBContext dbContext
    ) : IRequestHandler<Request, ErrorOr<IEnumerable<CameraDTO>>>
    {
        public async Task<ErrorOr<IEnumerable<CameraDTO>>> Handle(Request request, CancellationToken cancellationToken)
        {
            var isFacilityExisted = await dbContext.Facilities.AnyAsync(x => x.Id == request.FacilityId, cancellationToken);

            if (isFacilityExisted is false)
            {
                return Errors.FacilityNotFound;
            }

            var cameras = await dbContext
                .Cameras
                .Where(c => c.FacilityId == request.FacilityId)
                .Include(c => c.Facility)
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => c.ToCameraDTO())
                .ToListAsync(cancellationToken);

            return cameras;
        }
    }
}
