
using SmartCitySurveillance.Models.Incidents;

namespace SmartCitySurveillance.Core.Features.Incidents;

/// <summary>
/// Get List Uploaded Attachment By Incident Id
/// </summary>
public class GetListAttachmentByIncidentId
{
    public class Endpoint : IEndpoint
    {
        public Task ConfigureEndpoint(IEndpointRouteBuilder app)
        {
            var group = app.IncidentGroup();

            group.MapGet("/Attachment/{incidentId:int}/GetList", GetListAttachmentByIncidentIdAsync)
                .WithSummary("Get list Attachments by Incident")
                .RequireAuthorization();

            return Task.CompletedTask;
        }

        public async Task<IResult> GetListAttachmentByIncidentIdAsync([FromRoute] int incidentId, ISender sender)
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

    public class Request(int IncidentId) : IRequest<ErrorOr<IEnumerable<IncidentAttachmentDTO>>>
    {
        public int IncidentId { get; } = IncidentId;
    };

    public sealed class Handler(
        ApplicationDBContext dbContext,
        ICurrentStaffService currentStaff
    ) : IRequestHandler<Request, ErrorOr<IEnumerable<IncidentAttachmentDTO>>>
    {
        public async Task<ErrorOr<IEnumerable<IncidentAttachmentDTO>>> Handle(Request request, CancellationToken cancellationToken)
        {
            var incident = await dbContext.Incidents.AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.IncidentId, cancellationToken);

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

            var attachments = await dbContext
                .IncidentAttachments
                .Where(c => c.IncidentId == request.IncidentId)
                .AsNoTracking()
                .OrderBy(c => c.UploadedUtc)
                .Select(c => c.ToIncidentAttachmentDTO())
                .ToListAsync(cancellationToken);

            return attachments;
        }
    }
}
