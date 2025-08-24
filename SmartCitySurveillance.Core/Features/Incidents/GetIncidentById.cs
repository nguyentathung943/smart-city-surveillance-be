using SmartCitySurveillance.Models.Incidents;

namespace SmartCitySurveillance.Core.Features.Incidents;

/// <summary>
/// Get Incident by Id
/// </summary>
public class GetIncidentById
{
    public class Endpoint : IEndpoint
    {
        public Task ConfigureEndpoint(IEndpointRouteBuilder app)
        {
            var group = app.IncidentGroup();

            group.MapGet("/GetById/{incidentId:int}", GetIncidentByIdAsync)
                .WithSummary("Get Incident Details by ID")
                .RequireAuthorization();

            return Task.CompletedTask;
        }

        public async Task<IResult> GetIncidentByIdAsync([FromRoute] int incidentId, ISender sender)
        {
            var response = await sender.Send(new Request(incidentId));

            var problemDetails = new ProblemDetails
            {
                Title = "Bad Request",
                Status = StatusCodes.Status400BadRequest,
                Detail = response.FirstError.Description
            };

            return response.IsError ? Results.BadRequest(problemDetails) : Results.Ok(response.Value);
        }
    }

    public class Request(int IncidentId) : IRequest<ErrorOr<IncidentDTO>>
    {
        public int IncidentId { get; } = IncidentId;
    };

    public sealed class Handler(
        ApplicationDBContext dbContext,
        ICurrentStaffService currentStaff
    ) : IRequestHandler<Request, ErrorOr<IncidentDTO>>
    {
        public async Task<ErrorOr<IncidentDTO>> Handle(Request request, CancellationToken cancellationToken)
        {
            var incident = await dbContext.Incidents
                .Include(x => x.Camera)
                .Include(x => x.GuardStaff)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == request.IncidentId, cancellationToken);

            if (incident is null)
            {
                return Errors.IncidentNotFound;
            }

            var isOpsStaff = currentStaff.IsOperatorStaff;

            if (isOpsStaff is false)
            {
                var staffId = currentStaff.StaffId.GetValueOrDefault(0);

                if (staffId != incident.AssignedGuardStaffId)
                {
                    return Errors.IncidentNotAuthorized;
                }
            }

            return incident.ToIncidentDTO();
        }
    }
}
