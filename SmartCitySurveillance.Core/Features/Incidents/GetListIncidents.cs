
using SmartCitySurveillance.Models.Incidents;

namespace SmartCitySurveillance.Core.Features.Incidents;

/// <summary>
/// Get List Incidents
/// Ops -> Get All Incidents
/// Security Staff -> Can only get assigned Incidents
/// </summary>
public class GetListIncidents
{
    public class Endpoint : IEndpoint
    {
        public Task ConfigureEndpoint(IEndpointRouteBuilder app)
        {
            var group = app.IncidentGroup();

            group.MapGet("/GetList", GetListIncidentsAsync)
                .WithSummary("Get List Incidents")
                .RequireAuthorization();

            return Task.CompletedTask;
        }

        public async Task<IResult> GetListIncidentsAsync(ISender sender)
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

    public class Request() : IRequest<ErrorOr<IEnumerable<IncidentDTO>>> {};

    public sealed class Handler(
        ApplicationDBContext dbContext,
        ICurrentStaffService currentStaff
    ) : IRequestHandler<Request, ErrorOr<IEnumerable<IncidentDTO>>>
    {
        public async Task<ErrorOr<IEnumerable<IncidentDTO>>> Handle(Request request, CancellationToken cancellationToken)
        {
            var isOpsStaff = currentStaff.IsOperatorStaff;

            var query = dbContext.Incidents
                .Include(x => x.Camera)
                .Include(x => x.GuardStaff)
                .AsQueryable()
                .AsNoTracking();

            if (isOpsStaff is false)
            {
                var staffId = currentStaff.StaffId.GetValueOrDefault(0);
                query = query.Where(x => x.AssignedGuardStaffId == staffId);
            }

            var incidents = await query.OrderBy(x=> x.CreatedUtc).Select(x => x.ToIncidentDTO()).ToListAsync(cancellationToken);

            return incidents;
        }
    }
}
