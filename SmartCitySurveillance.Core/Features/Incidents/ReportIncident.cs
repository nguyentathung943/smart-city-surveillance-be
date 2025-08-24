using SmartCitySurveillance.Models.Incidents;
using System.Text.Json;

namespace SmartCitySurveillance.Core.Features.Incidents;

/// <summary>
/// Assumption: This endpoint act as Incident Reporter Service Publisher
/// </summary>
public class ReportIncident
{
    public class Endpoint : IEndpoint
    {
        public Task ConfigureEndpoint(IEndpointRouteBuilder app)
        {
            var group = app.IncidentGroup();

            group.MapPost("ReportIncident", ReportIncidentAsync)
                .WithSummary("Assumption Endpoint to be called by Alarm System to report an Incident")
                .RequireAuthorization(p => p.RequireRole(nameof(UserRole.Operator)));

            return Task.CompletedTask;
        }

        public async Task<IResult> ReportIncidentAsync(ReportIncidentCommand incident, ISender sender)
        {
            var response = await sender.Send(incident);

            var problemDetails = new ProblemDetails
            {
                Title = "Bad Request",
                Status = StatusCodes.Status400BadRequest,
                Detail = response.FirstError.Description
            };

            return response.IsError ? Results.BadRequest(problemDetails) : Results.Ok(response.Value);
        }
    }

    public class Validator : AbstractValidator<ReportIncidentCommand>
    {
        public Validator()
        {
            RuleFor(c => c.CameraId).NotEmpty().WithMessage("CameraId is required!");
            RuleFor(c => c.IncidentTypeName).NotEmpty().WithMessage("Incident Type Name is required!");
            RuleFor(c => c.Instruction).NotEmpty().WithMessage("Instruction is required!");
        }
    }

    public record ReportIncidentCommand : IncidentReportRequest, IRequest<ErrorOr<int>> {};

    public sealed class Handler(
        ApplicationDBContext dbContext,
        IValidator<ReportIncidentCommand> validator
    ) : IRequestHandler<ReportIncidentCommand, ErrorOr<int>>
    {
        public async Task<ErrorOr<int>> Handle(ReportIncidentCommand request, CancellationToken cancellationToken)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                var validationResult = await validator.ValidateAsync(request, cancellationToken);

                if (!validationResult.IsValid)
                    return Errors.ValidationError(validationResult.Errors.First().ErrorMessage);

                var camera = await dbContext.Cameras.AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.CameraId, cancellationToken);

                if (camera is null)
                {
                    return Errors.CameraNotFound;
                }

                var incidentEvent = new IncidentEventDTO()
                {
                    EventId = Guid.NewGuid().ToString(),
                    CameraId = camera.Id,
                    Instruction = request.Instruction,
                    IncidentTypeName = request.IncidentTypeName,
                    OccurredAt = DateTimeOffset.UtcNow
                };

                var outBoxMessage = new OutboxMessage()
                {
                    EventType = nameof(IncidentEventDTO),
                    Payload = JsonSerializer.Serialize(incidentEvent)
                };

                await dbContext.OutboxMessages.AddAsync(outBoxMessage, cancellationToken);

                await dbContext.SaveChangesAsync(cancellationToken);

                // Creating Incident Record
                var incident = new Incident
                {
                    ExternalEventId = incidentEvent.EventId,
                    CameraId = incidentEvent.CameraId,
                    IncidentTypeName = incidentEvent.IncidentTypeName,
                    Instruction = incidentEvent.Instruction,
                    CreatedUtc = DateTime.UtcNow
                };

                await dbContext.Incidents.AddAsync(incident, cancellationToken);

                await dbContext.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return incident.Id;
            }
            catch (Exception ex) {
                await transaction.RollbackAsync(cancellationToken);

                return Error.Failure(description: ex.Message);
            }
        }
    }
}
