using SmartCitySurveillance.Models.Incidents;

namespace SmartCitySurveillance.Core.Features.Incidents;

/// <summary>
/// Get Attachment By Id
/// </summary>
public class GetAttachmentById
{
    public class Endpoint : IEndpoint
    {
        public Task ConfigureEndpoint(IEndpointRouteBuilder app)
        {
            var group = app.IncidentGroup();

            group.MapGet("/Attachment/{attachment:int}", GetListAttachmentByIncidentIdAsync)
                .WithSummary("Get Attachment by Id")
                .RequireAuthorization();

            return Task.CompletedTask;
        }

        public async Task<IResult> GetListAttachmentByIncidentIdAsync([FromRoute] int attachment, ISender sender)
        {
            var response = await sender.Send(new Request(attachment));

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

            return Results.File(response.Value.FileStream, response.Value.ContentType, enableRangeProcessing: false);
        }
    }

    public class Request(int AttachmentId) : IRequest<ErrorOr<GetIncidentAttachmentFileStreamResponse>>
    {
        public int AttachmentId { get; } = AttachmentId;
    };

    public sealed class Handler(
        ApplicationDBContext dbContext,
        ICurrentStaffService currentStaff,
        IIncidentAttachmentService attachmentService
    ) : IRequestHandler<Request, ErrorOr<GetIncidentAttachmentFileStreamResponse>>
    {
        public async Task<ErrorOr<GetIncidentAttachmentFileStreamResponse>> Handle(Request request, CancellationToken cancellationToken)
        {
            var attachment = await dbContext.IncidentAttachments
                .Include(x => x.Incident)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == request.AttachmentId, cancellationToken);

            if (attachment is null)
            {
                return Errors.AttachmentNotFound;
            }

            var isOpsStaff = currentStaff.IsOperatorStaff;

            if (isOpsStaff is false)
            {
                var staffId = currentStaff.StaffId.GetValueOrDefault(0);

                if (staffId != attachment.Incident.AssignedGuardStaffId)
                {
                    return Errors.AttachmentNotAuthorized;
                }
            }

            var getFileStreamResponse = await attachmentService.GetAttachmentFileStreamAsync(attachment);

            if (getFileStreamResponse.IsError)
            {
                return getFileStreamResponse.FirstError;
            }

            return getFileStreamResponse.Value;
        }
    }
}
