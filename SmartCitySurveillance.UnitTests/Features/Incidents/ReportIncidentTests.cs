using SmartCitySurveillance.Core.Features.Incidents;
using SmartCitySurveillance.Domain;
using SmartCitySurveillance.Models.Incidents;

namespace SmartCitySurveillance.UnitTests.Features.Incidents;

public class ReportIncident_Endpoint_Tests
{
    [Fact]
    public async Task ReturnsIncidentId_When_SenderSucceeds()
    {
        // Arrange
        var endpoint = new ReportIncident.Endpoint();

        var cmd = new ReportIncident.ReportIncidentCommand
        {
            CameraId = 301,
            IncidentTypeName = "Tamper",
            Instruction = "Inspect housing"
        };

        var createdIncidentId = 101;

        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(cmd, It.IsAny<CancellationToken>()))
              .ReturnsAsync(createdIncidentId);

        // Act
        var result = await endpoint.ReportIncidentAsync(cmd, sender.Object);

        // Assert
        var ok = Assert.IsType<Ok<int>>(result);
        Assert.Equal(createdIncidentId, ok.Value);
    }

    [Fact]
    public async Task ReturnsBadRequest_When_SenderError()
    {
        // Arrange
        var endpoint = new ReportIncident.Endpoint();

        var cmd = new ReportIncident.ReportIncidentCommand
        {
            CameraId = 0,
            IncidentTypeName = "",
            Instruction = ""
        };

        var sender = new Mock<ISender>();
        var validationError = Errors.ValidationError("CameraId is required!");
        sender.Setup(s => s.Send(cmd, It.IsAny<CancellationToken>()))
              .ReturnsAsync(validationError);

        // Act
        var result = await endpoint.ReportIncidentAsync(cmd, sender.Object);

        // Assert
        var bad = Assert.IsType<BadRequest<ProblemDetails>>(result);
        Assert.NotNull(bad.Value);
        Assert.Equal(StatusCodes.Status400BadRequest, bad.Value.Status);
        Assert.Equal("Bad Request", bad.Value.Title);
        Assert.Equal("CameraId is required!", bad.Value.Detail);
    }
}


public class ReportIncident_Handler_Tests : TestBase
{
    [Fact]
    public async Task ReturnsValidationError_When_RequiredFieldsMissing()
    {
        // Arrange
        var dbContext = GetDBContext();
        var validator = new ReportIncident.Validator();
        var handler = new ReportIncident.Handler(dbContext, validator);

        var cmd = new ReportIncident.ReportIncidentCommand
        {
            CameraId = 0,
            IncidentTypeName = "",
            Instruction = ""
        };

        // Act
        var result = await handler.Handle(cmd, CancellationToken.None);

        // Assert
        Assert.True(result.IsError);
        Assert.Equal("CameraId is required!", result.FirstError.Description);
    }

    [Fact]
    public async Task ReturnsError_When_CameraNotFound_And_NoOutboxPersisted()
    {
        // Arrange
        var dbContext = GetDBContext();
        var validator = new ReportIncident.Validator();
        var handler = new ReportIncident.Handler(dbContext, validator);

        var cmd = new ReportIncident.ReportIncidentCommand
        {
            CameraId = 999, 
            IncidentTypeName = "Tamper",
            Instruction = "Inspect housing"
        };

        // Act
        var result = await handler.Handle(cmd, CancellationToken.None);

        // Assert
        Assert.True(result.IsError);
        Assert.Equal(ErrorCodes.CameraNotFound, result.FirstError.Code);
        Assert.Empty(dbContext.OutboxMessages);
    }

    [Fact]
    public async Task ReturnSuccess_When_OutboxMesageCreated()
    {
        // Arrange
        var dbContext = GetDBContext();
        var staffCamera = SeedValidGuardWithCamera(dbContext);

        var validator = new ReportIncident.Validator();
        var handler = new ReportIncident.Handler(dbContext, validator);

        var cmd = new ReportIncident.ReportIncidentCommand
        {
            CameraId = staffCamera.CameraId,
            IncidentTypeName = "Tamper",
            Instruction = "Inspect housing"
        };

        // Act
        var result = await handler.Handle(cmd, CancellationToken.None);

        // Assert
        var createdIncident = dbContext.Incidents.Single();
        Assert.False(result.IsError);
        Assert.Equal(createdIncident.Id, result.Value);
        Assert.Equal(createdIncident.ExternalEventId, createdIncident.ExternalEventId);

        var outbox = dbContext.OutboxMessages.Single();
        Assert.Equal(nameof(IncidentEventDTO), outbox.EventType);
        Assert.False(string.IsNullOrWhiteSpace(outbox.Payload));

        var evt = JsonSerializer.Deserialize<IncidentEventDTO>(outbox.Payload);
        Assert.NotNull(evt);
        Assert.Equal(createdIncident.CameraId, evt!.CameraId);
        Assert.Equal("Tamper", evt.IncidentTypeName);
        Assert.Equal("Inspect housing", evt.Instruction);
        Assert.False(string.IsNullOrWhiteSpace(evt.EventId));
    }
}
