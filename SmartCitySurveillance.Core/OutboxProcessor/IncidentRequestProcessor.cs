using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SmartCitySurveillance.Models.Incidents;
using SmartCitySurveillance.Models.Options;
using System.Text.Json;

namespace SmartCitySurveillance.Core.OutboxProcessor;

/// <summary>
/// Assumption: This Background Service act as Incident Reporter Service Subsriber
/// Dispatch Security Guard to the Incident by CameraId via Email Notification
/// </summary>
public class IncidentRequestProcessor : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly OutboxIncidentJobOptions _jobConfiguration;
    private readonly ILogger<IncidentRequestProcessor> _logger;
    public IncidentRequestProcessor(
        IServiceProvider serviceProvider,
        IOptions<OutboxIncidentJobOptions> options,
        ILogger<IncidentRequestProcessor> logger
    )
    {
        _serviceProvider = serviceProvider;
        _jobConfiguration = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var timer = new PeriodicTimer(_jobConfiguration.Interval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await ProcessJobAsync(stoppingToken);
        }
    }

    public async Task ProcessJobAsync(CancellationToken stoppingToken)
    {
        try
        {
            _logger.LogInformation("Outpost Processor - Star Job");

            using var scope = _serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDBContext>();

            var messagesBatch = await dbContext.OutboxMessages
                  .Where(x =>
                    x.DispatchedUtc == null &&
                    x.ErrorCode == null &&
                    string.Equals(x.EventType, nameof(IncidentEventDTO)))
                  .OrderBy(x => x.Id)
                  .Take(_jobConfiguration.BatchSize)
                  .ToListAsync(stoppingToken);

            if (messagesBatch.Count == 0)
            {
                _logger.LogInformation("Outpost Processor - No messages found, skipping Job!");
                return;
            }

            foreach (var job in messagesBatch)
            {
                try
                {
                    var evt = JsonSerializer.Deserialize<IncidentEventDTO>(job.Payload)
                        ?? throw new InvalidOperationException("Invalid IncidentEventDTO payload.");

                    var staff = await dbContext
                        .StaffCameras
                        .AsNoTracking()
                        .Where(x => x.CameraId == evt.CameraId)
                        .Include(x => x.Staff)
                        .Select(x => x.Staff)
                        .FirstOrDefaultAsync(stoppingToken);

                    // Return error if Security Guard not found
                    if (staff is null)
                    {
                        job.ErrorCode = ScopeErrors.SecurityGuardNotFound.Code;
                        job.ErrorMessage = ScopeErrors.SecurityGuardNotFound.Description;

                        await dbContext.SaveChangesAsync(stoppingToken);
                        continue;
                    }

                    // Return error if Security Guard's Email not found
                    if (string.IsNullOrEmpty(staff.EmailAdress))
                    {
                        job.ErrorCode = ScopeErrors.SecurityGuardEmailNotFound.Code;
                        job.ErrorMessage = ScopeErrors.SecurityGuardEmailNotFound.Description;

                        await dbContext.SaveChangesAsync(stoppingToken);
                        continue;
                    }

                    // Dispatching Guard & Notification
                    var utcNow = DateTime.UtcNow;

                    var incident = await dbContext.Incidents.FirstOrDefaultAsync(ic => string.Equals(ic.ExternalEventId, evt.EventId), stoppingToken);

                    if (incident is null)
                    {
                        job.ErrorCode = ScopeErrors.IncidentNotFound.Code;
                        job.ErrorMessage = ScopeErrors.IncidentNotFound.Description;

                        await dbContext.SaveChangesAsync(stoppingToken);
                        continue;
                    }

                    _logger.LogInformation($"Outpost Processor - Incident found with {nameof(Incident.ExternalEventId)} of: {incident.ExternalEventId}");

                    // Notifying staff with Email
                    await NotifySecurityGuardAsync(incident, staff);

                    incident.AssignedGuardStaffId = staff.Id;
                    job.DispatchedUtc = utcNow;
                    await dbContext.SaveChangesAsync(stoppingToken);

                    _logger.LogInformation($"Outpost Processor - Security Guard with {staff.EmailAdress} dispatched");
                }
                catch (Exception ex)
                {
                    var error = ScopeErrors.FailedToProcessMessage(ex.Message);

                    job.ErrorCode = error.Code;
                    job.ErrorMessage = error.Description;

                    _logger.LogError($"Outpost Processor - Failed to Process Message - {job.ErrorMessage}");
                    await dbContext.SaveChangesAsync(stoppingToken);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError($"Outpost Processor - Failed to proceed - {ex.Message}");
        }
    }

    async Task NotifySecurityGuardAsync(Incident incident, Staff guard)
    {
        var url = $"{_jobConfiguration.IncidentUrlBase}/{incident.Id}";
        var subject = $"[SCS] Incident #{incident.Id} – Camera {incident.CameraId}";
        var body =
            $@"<p>Hi {guard.StaffName},</p>
            <p>You have been assigned to an incident.</p>
            <ul>
              <li><b>Incident ID:</b> {incident.Id}</li>
              <li><b>Camera:</b> {incident.CameraId}</li>
              <li><b>Type:</b> {incident.IncidentTypeName}</li>
              <li><b>Instruction:</b> {incident.Instruction}</li>
            </ul>
            <p>Follow instructions here: <a href=""{url}"">{url}</a></p>";
        using var scope = _serviceProvider.CreateScope();
        var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();

        await emailService.SendEmailWithHTMLBodyAsync(guard.EmailAdress, subject, body);
    }

    public class ScopeErrors
    {
        public static Error FailedToProcessMessage(string? errorMessage = null) => Error.NotFound(ScopeErrorCodes.FailedToProcessMessage, !string.IsNullOrEmpty(errorMessage) ? errorMessage : "Failed to process message!");
        public static readonly Error IncidentNotFound = Error.NotFound(ScopeErrorCodes.IncidentNotFound, "Incident Not Found!");
        public static readonly Error SecurityGuardNotFound = Error.NotFound(ScopeErrorCodes.SecurityGuardNotFound, "Assigned Security Guard Not Found For Camera!");
        public static readonly Error SecurityGuardEmailNotFound = Error.NotFound(ScopeErrorCodes.SecurityGuardEmailNotFound, "Security Guard's Email Address Not Found!");
    }

    public class ScopeErrorCodes
    {
        public const string FailedToProcessMessage = "[[FAILED_TO_PROCESS_MESSAGE]]";
        public const string SecurityGuardNotFound = "[[GUARD_NOT_FOUND]]";
        public const string IncidentNotFound = "[[_NOT_FOUND]]";
        public const string SecurityGuardEmailNotFound = "[[GUARD_EMAIL_NOT_FOUND]]";
    }
}
