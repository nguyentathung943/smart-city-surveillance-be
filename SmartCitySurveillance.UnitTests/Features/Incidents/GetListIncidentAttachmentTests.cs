using SmartCitySurveillance.Core.Features.Incidents;
using SmartCitySurveillance.Models.Incidents;

namespace SmartCitySurveillance.UnitTests.Features.Incidents;

public class GetListAttachments_Endpoint_Tests
{
    [Fact]
    public async Task GetListByIncidentId_ReturnsOk_With_AttachmentDTOs()
    {
        // Arrange
        var endpoint = new GetListAttachmentByIncidentId.Endpoint();
        var incidentId = 1234;

        var items = new List<IncidentAttachmentDTO>
        {
            new IncidentAttachmentDTO { Id = 1, IncidentId = incidentId, AttachmentName = "a", AttachmentExtension = ".png", UploadedUtc = DateTime.UtcNow.AddMinutes(-2) },
            new IncidentAttachmentDTO { Id = 2, IncidentId = incidentId, AttachmentName = "b", AttachmentExtension = ".jpg", UploadedUtc = DateTime.UtcNow.AddMinutes(-1) },
        };

        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<GetListAttachmentByIncidentId.Request>(r => r.IncidentId == incidentId),
                                 It.IsAny<CancellationToken>()))
              .ReturnsAsync(items);

        // Act
        var result = await endpoint.GetListAttachmentByIncidentIdAsync(incidentId, sender.Object);

        // Assert
        var ok = Assert.IsType<Ok<IEnumerable<IncidentAttachmentDTO>>>(result);
        Assert.NotNull(ok.Value);
        Assert.Equal(2, ok.Value.Count());
    }

    [Fact]
    public async Task GetListByIncidentId_ReturnsBadRequest_OnError()
    {
        // Arrange
        var endpoint = new GetListAttachmentByIncidentId.Endpoint();
        var incidentId = 9999;
        var errorMessage = "Incident not found";
        var err = Error.NotFound(description: errorMessage);

        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<GetListAttachmentByIncidentId.Request>(r => r.IncidentId == incidentId),
                                 It.IsAny<CancellationToken>()))
              .ReturnsAsync(err);

        // Act
        var result = await endpoint.GetListAttachmentByIncidentIdAsync(incidentId, sender.Object);

        // Assert
        var bad = Assert.IsType<BadRequest<ProblemDetails>>(result);
        Assert.NotNull(bad.Value);
        Assert.Equal(StatusCodes.Status400BadRequest, bad.Value.Status);
        Assert.Equal("Bad Request", bad.Value.Title);
        Assert.Equal(errorMessage, bad.Value.Detail);
    }
}

public class GetListAttachments_Handler_Tests : TestBase
{
    [Fact]
    public async Task GetListByIncidentId_ReturnsError_When_IncidentNotFound()
    {
        // Arrange
        var dbContext = GetDBContext();
        var current = new Mock<ICurrentStaffService>();
        current.SetupGet(s => s.StaffId).Returns(999);

        var handler = new GetListAttachmentByIncidentId.Handler(dbContext, current.Object);

        // Act
        var result = await handler.Handle(new GetListAttachmentByIncidentId.Request(9999), CancellationToken.None);

        // Assert
        Assert.True(result.IsError);
        Assert.Equal(Errors.IncidentNotFound.Code, result.FirstError.Code);
    }

    [Fact]
    public async Task GetListByIncidentId_ReturnsError_When_GuardNotAssigned()
    {
        // Arrange
        var dbContext = GetDBContext();
        var incident = SeedValidIncident(dbContext);

        var current = new Mock<ICurrentStaffService>();
        current.SetupGet(s => s.StaffId).Returns(999);

        var handler = new GetListAttachmentByIncidentId.Handler(dbContext, current.Object);

        // Act
        var result = await handler.Handle(new GetListAttachmentByIncidentId.Request(incident.Id), CancellationToken.None);

        // Assert
        Assert.True(result.IsError);
        Assert.Equal(Errors.IncidentNotAuthorized.Code, result.FirstError.Code);
    }

    [Fact]
    public async Task GetListByIncidentId_ReturnsEmptyList_When_NoAttachments()
    {
        // Arrange
        var dbContext = GetDBContext();
        var incident = SeedValidIncident(dbContext);

        var current = new Mock<ICurrentStaffService>();
        current.SetupGet(s => s.StaffId).Returns(incident.AssignedGuardStaffId);

        var handler = new GetListAttachmentByIncidentId.Handler(dbContext, current.Object);

        // Act
        var result = await handler.Handle(new GetListAttachmentByIncidentId.Request(incident.Id), CancellationToken.None);

        // Assert
        Assert.False(result.IsError);
        Assert.Empty(result.Value);
    }

    [Fact]
    public async Task GetListByIncidentId_ReturnsAttachments_OrderedByUploadedUtc()
    {
        // Arrange
        var dbContext = GetDBContext();
        var attachments = SeedValidIncidentAttachments(dbContext);
        var incidentId = attachments.First().IncidentId;
        var incident = await dbContext.Incidents.AsNoTracking().FirstOrDefaultAsync(i => i.Id == incidentId);
        var current = new Mock<ICurrentStaffService>();

        current.SetupGet(s => s.StaffId).Returns(incident?.AssignedGuardStaffId);

        var handler = new GetListAttachmentByIncidentId.Handler(dbContext, current.Object);

        // Act
        var result = await handler.Handle(new GetListAttachmentByIncidentId.Request(incidentId), CancellationToken.None);

        // Assert
        Assert.False(result.IsError);

        var list = result.Value.ToList();
        Assert.Equal(attachments.Count, list.Count);
        Assert.Equal(attachments[0].AttachmentName, list[0].AttachmentName);
        Assert.Equal(attachments[1].AttachmentName, list[1].AttachmentName);
    }
}
