
namespace SmartCitySurveillance.Core.Features.CameraStreams;

public class ServeStreamSegment
{
    public class Endpoint : IEndpoint
    {
        public Task ConfigureEndpoint(IEndpointRouteBuilder app)
        {
            var group = app.CameraStreamGroup();

            group.MapGet("{cameraId:int}/{segment}", ServeCameraStreamAsync)
                .WithSummary("Serve Camera Stream Segment")
                .RequireAuthorization(AppPolicies.CanViewCameraStream);

            return Task.CompletedTask;
        }

        public async Task<IResult> ServeCameraStreamAsync([FromRoute] int cameraId, [FromRoute] string segment, ISender sender)
        {
            var response = await sender.Send(new Request(cameraId, segment));

            var problemDetails = new ProblemDetails
            {
                Title = "Bad Request",
                Status = StatusCodes.Status400BadRequest,
                Detail = response.FirstError.Description
            };

            if (response.IsError)
            {
                return Results.BadRequest(problemDetails);
            }

            var path = response.Value;

            return Results.File(path, "video/mp2t", enableRangeProcessing: true);
        }
    }

    public class Request(int CameraId, string SegmentName) : IRequest<ErrorOr<string>>
    {
        public int CameraId { get; } = CameraId;
        public string SegmentName { get; } = SegmentName;
    };

    public sealed class Handler(
        ApplicationDBContext dbContext,
        ICurrentStaffService currentStaff,
        ICameraStreamUrlBuilderService cameraStreamUrlBuilderService
    ) : IRequestHandler<Request, ErrorOr<string>>
    {
        public async Task<ErrorOr<string>> Handle(Request request, CancellationToken cancellationToken)
        {
            var camera = await dbContext.Cameras.AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.CameraId, cancellationToken);

            if (camera is null)
            {
                return Errors.CameraNotFound;
            }

            var isOpsStaff = currentStaff.IsOperatorStaff;

            if (isOpsStaff is false)
            {
                var staffId = currentStaff.StaffId.GetValueOrDefault(0);

                var isAssignedCamera = await dbContext.StaffCameras.AnyAsync(x => x.StaffId == staffId && x.CameraId == request.CameraId, cancellationToken);

                if (!isAssignedCamera)
                {
                    return Errors.CameraNotAuthorized;
                }
            }

            var path = cameraStreamUrlBuilderService.BuildSegmentPath(camera.ToCameraDTO(), request.SegmentName);

            if (!File.Exists(path)) return ScopeErrors.StreamResourceNotFound;

            return path;
        }
    }

    public class ScopeErrors
    {
        public static readonly Error StreamResourceNotFound = Error.NotFound(ScopeErrorCodes.StreamResourceNotFound, "Stream Resource Not Found!");
    }

    public class ScopeErrorCodes
    {
        public const string StreamResourceNotFound = "[[STREAM_RESOURCE_NOT_FOUND]]";
    }
}
