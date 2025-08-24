using SmartCitySurveillance.Core.OutboxProcessor;
using SmartCitySurveillance.Models.Incidents;

namespace SmartCitySurveillance.UnitTests.OutboxProcessor;

public class IncidentRequestProcessorTests: TestBase
{
    private readonly IncidentRequestProcessor _processor;
    private readonly IOptions<OutboxIncidentJobOptions> _jobOptions;
    private readonly Mock<IEmailService> _emailService = new();

    protected override void ConfigureServices(IServiceCollection services)
    {
        _emailService.Setup(s => s.SendEmailWithHTMLBodyAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
             .ReturnsAsync(Unit.Value);

        services.AddScoped<IEmailService>(_ => _emailService.Object);

        base.ConfigureServices(services);
    }

    public IncidentRequestProcessorTests()
    {
        var cfg = new ConfigurationBuilder()
            .AddInMemoryCollection(new[]
            {
                new KeyValuePair<string,string?>("OutboxIncidentJobConfigurations:Interval","00:00:01"),
                new KeyValuePair<string,string?>("OutboxIncidentJobConfigurations:BatchSize","50"),
                new KeyValuePair<string,string?>("OutboxIncidentJobConfigurations:IncidentUrlBase","https://app.local/incidents")
            })
            .Build();

        _jobOptions = Options.Create(
            cfg.GetSection("OutboxIncidentJobConfigurations").Get<OutboxIncidentJobOptions>()!
        );

        var logger = Provider.GetRequiredService<ILogger<IncidentRequestProcessor>>();

        _processor = new IncidentRequestProcessor(Provider, _jobOptions, logger);
    }

    [Fact]
    public async Task NoOutboxMessages_SkipTheProcessor()
    {
        // Arrange
        var dbContext = GetDBContext();

        // Act
        await _processor.ProcessJobAsync(CancellationToken.None);

        // Assert
        Assert.Empty(dbContext.Incidents);
        Assert.Empty(dbContext.OutboxMessages);
    }

    [Fact]
    public async Task FailedToParseTheMessagePayload_SetsFailedToProcessMessage()
    {
        // Arrange: corrupt JSON
        var dbContext = GetDBContext();
        SeedIncidentOutBoxMessageWithCorruptedPayload(dbContext);

        // Act
        await _processor.ProcessJobAsync(CancellationToken.None);

        // Assert
        Assert.Empty(dbContext.Incidents);
        var outbox = await dbContext.OutboxMessages.AsNoTracking().SingleAsync();
        Assert.Equal(IncidentRequestProcessor.ScopeErrorCodes.FailedToProcessMessage, outbox.ErrorCode);
        Assert.False(string.IsNullOrWhiteSpace(outbox.ErrorMessage));
    }

    [Fact]
    public async Task SaveErrorCode_WhenFoundNoAssignedSecurityGuard()
    {
        // Arrange:
        EnqueueIncident("evt-2", 99, "Tamper", "Inspect housing");

        // Act
        await _processor.ProcessJobAsync(CancellationToken.None);

        // Assert
        var dbContext = GetDBContext();
        Assert.Empty(dbContext.Incidents);
        var outbox = await dbContext.OutboxMessages.AsNoTracking().SingleAsync();

        Assert.Equal(IncidentRequestProcessor.ScopeErrorCodes.SecurityGuardNotFound, outbox.ErrorCode);
        Assert.False(string.IsNullOrWhiteSpace(outbox.ErrorMessage));
    }

    [Fact]
    public async Task SaveErrorCode_WhenGuardEmailMissing()
    {
        // Arrange: guard without email
        var dbContext = GetDBContext();
        var invalidStaffCamera = SeedInvalidGuardWithCamera(dbContext);
        EnqueueIncident("evt-3", invalidStaffCamera.CameraId, "Fire", "Pull extinguisher");

        // Act
        await _processor.ProcessJobAsync(CancellationToken.None);

        // Assert
        Assert.Empty(dbContext.Incidents);
        var outbox = await dbContext.OutboxMessages.AsNoTracking().SingleAsync();
        Assert.Equal(IncidentRequestProcessor.ScopeErrorCodes.SecurityGuardEmailNotFound, outbox.ErrorCode);
        Assert.False(string.IsNullOrWhiteSpace(outbox.ErrorMessage));
    }

    [Fact]
    public async Task CreatesIncident_WhenGuardAndEmailExist()
    {
        // Arrange
        var db = GetDBContext();
        var incident = SeedValidIncident(db);

        EnqueueIncident(incident.ExternalEventId, incident.CameraId, incident.IncidentTypeName, incident.Instruction);

        // Act
        await _processor.ProcessJobAsync(CancellationToken.None);

        // Assert
        var createdIncident = db.Incidents.AsNoTracking().First(i => i.ExternalEventId == incident.ExternalEventId);
        Assert.Equal(incident.CameraId, createdIncident.CameraId);
        Assert.Equal(incident.AssignedGuardStaffId, createdIncident.AssignedGuardStaffId);
        Assert.Equal(createdIncident.IncidentTypeName, createdIncident.IncidentTypeName);
        Assert.Equal(createdIncident.Instruction, createdIncident.Instruction);

        var outbox = db.OutboxMessages.AsNoTracking().Single();
        Assert.Null(outbox.ErrorCode);
        Assert.Null(outbox.ErrorMessage);
        Assert.NotNull(outbox.DispatchedUtc);

        _emailService.Verify(
            s => s.SendEmailWithHTMLBodyAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Once
        );
    }

    /// <summary>
    /// Helper function to help publish the Incident
    /// </summary>
    /// <param name="eventId"></param>
    /// <param name="cameraId"></param>
    /// <param name="typeName"></param>
    /// <param name="instruction"></param>
    private void EnqueueIncident(string eventId, int cameraId, string typeName, string instruction)
    {
        var db = GetDBContext();

        var evt = new IncidentEventDTO
        {
            EventId = eventId,
            CameraId = cameraId,
            IncidentTypeName = typeName,
            Instruction = instruction,
            OccurredAt = DateTimeOffset.UtcNow
        };

        var messsage = new OutboxMessage
        {
            EventType = nameof(IncidentEventDTO),
            Payload = JsonSerializer.Serialize(evt),
            CreatedUtc = DateTime.UtcNow
        };

        SeedIncidentOutBoxMessage(db, messsage);
    }
}
