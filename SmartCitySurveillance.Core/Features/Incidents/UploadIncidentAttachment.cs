
namespace SmartCitySurveillance.Core.Features.Incidents;

/// <summary>
/// Upload Attachment By Security Guard
/// </summary>
public class UploadIncidentAttachment
{
    public class Endpoint : IEndpoint
    {
        public sealed class UploadForm
        {
            public IFormFile File { get; set; } = default!;
        }

        public Task ConfigureEndpoint(IEndpointRouteBuilder app)
        {
            var group = app.IncidentGroup();

            group.MapPost("/Attachment/{incidentId:int}", UploadIncidentAttachmentAsync)
                .WithSummary("Upload Attachment for Incident by Security Guard")
                .RequireAuthorization(p => p.RequireRole(nameof(UserRole.SecurityGuard)))
                .DisableAntiforgery();

            return Task.CompletedTask;
        }

        public async Task<IResult> UploadIncidentAttachmentAsync([FromForm] UploadForm form, [FromRoute] int incidentId, ISender sender)
        {
            var response = await sender.Send(new Request(form.File, incidentId));

            var problemDetails = new ProblemDetails
            {
                Title = "Bad Request",
                Status = StatusCodes.Status400BadRequest,
                Detail = response.FirstError.Description
            };

            return response.IsError ? Results.BadRequest(problemDetails) : Results.Ok();
        }
    }

    public class Request(IFormFile File, int IncidentId) : IRequest<ErrorOr<Unit>>
    {
        public IFormFile File { get; } = File;
        public int IncidentId { get; } = IncidentId;
    };

    public sealed class Handler(
        ApplicationDBContext dbContext,
        ICurrentStaffService currentStaff,
        IIncidentAttachmentService attachmentService
    ) : IRequestHandler<Request, ErrorOr<Unit>>
    {
        public async Task<ErrorOr<Unit>> Handle(Request request, CancellationToken cancellationToken)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                var incident = await dbContext.Incidents.AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.IncidentId, cancellationToken);

                if (incident is null)
                {
                    return Errors.IncidentNotFound;
                }

                var staffId = currentStaff.StaffId.GetValueOrDefault(0);

                if (staffId != incident.AssignedGuardStaffId)
                {
                    return Errors.IncidentNotAuthorized;
                }

                var uploadFileResponse = await attachmentService.UploadAttachmentAsync(request.File, request.IncidentId, cancellationToken);

                if (uploadFileResponse.IsError)
                {
                    return uploadFileResponse.FirstError;
                }

                var attachment = new IncidentAttachment()
                {
                    AttachmentName = uploadFileResponse.Value.AttachmentName,
                    AttachmentExtension = uploadFileResponse.Value.AttachmentExtension,
                    IncidentId = request.IncidentId,
                    UploadedUtc = DateTime.UtcNow
                };

                await dbContext.IncidentAttachments.AddAsync(attachment, cancellationToken);

                await dbContext.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return Unit.Value;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync(cancellationToken);
                return Error.Failure(description: ex.Message);
            }
        }
    }
}
