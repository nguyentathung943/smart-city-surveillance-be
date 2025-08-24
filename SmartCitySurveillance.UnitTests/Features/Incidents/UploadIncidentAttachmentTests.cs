using SmartCitySurveillance.Core.Features.Incidents;
using SmartCitySurveillance.Models.Incidents;
using UploadServiceError = SmartCitySurveillance.Core.Services.IncidentAttachmentService.ScopeErrors;
using UploadServiceErrorCodes = SmartCitySurveillance.Core.Services.IncidentAttachmentService.ScopeErrorCodes;

namespace SmartCitySurveillance.UnitTests.Features.Incidents;

public class UploadIncidentAttachment_Endpoints_Tests
{
    [Fact]
    public async Task Upload_ReturnsOk_OnSuccess()
    {
        // Arrange
        var endpoint = new UploadIncidentAttachment.Endpoint();
        var incidentId = 123;
        var formFile = new UploadIncidentAttachment.Endpoint.UploadForm()
        {
            File = new Mock<IFormFile>().Object
        };

        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<UploadIncidentAttachment.Request>(r => r.IncidentId == incidentId && r.File == formFile.File),
                                 It.IsAny<CancellationToken>()))
              .ReturnsAsync(Unit.Value);

        // Act
        var result = await endpoint.UploadIncidentAttachmentAsync(formFile, incidentId, sender.Object);

        // Assert
        var ok = Assert.IsType<Ok>(result);
        Assert.NotNull(ok);
    }

    [Fact]
    public async Task Upload_ReturnsBadRequest_OnServiceError()
    {
        // Arrange
        var endpoint = new UploadIncidentAttachment.Endpoint();
        var incidentId = 123;
        var formFile = new UploadIncidentAttachment.Endpoint.UploadForm()
        {
            File = new Mock<IFormFile>().Object
        };

        var sender = new Mock<ISender>();
        var err = Error.Conflict(description: "Invalid file type!");
        sender.Setup(s => s.Send(It.IsAny<UploadIncidentAttachment.Request>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(err);

        // Act
        var result = await endpoint.UploadIncidentAttachmentAsync(formFile, incidentId, sender.Object);

        // Assert
        var bad = Assert.IsType<BadRequest<ProblemDetails>>(result);
        Assert.NotNull(bad.Value);
        Assert.Equal(StatusCodes.Status400BadRequest, bad.Value.Status);
        Assert.Equal("Bad Request", bad.Value.Title);
        Assert.Equal("Invalid file type!", bad.Value.Detail);
    }
}

public class UploadIncidentAttachment_Handlers_Tests : TestBase
{
    [Fact]
    public async Task ReturnsError_When_IncidentNotFound()
    {
        // Arrange
        var db = GetDBContext();
        var current = new Mock<ICurrentStaffService>();
        current.SetupGet(s => s.StaffId).Returns(999);

        var svc = new Mock<IIncidentAttachmentService>();
        var handler = new UploadIncidentAttachment.Handler(db, current.Object, svc.Object);
        var file = new Mock<IFormFile>().Object;

        // Act
        var result = await handler.Handle(new UploadIncidentAttachment.Request(file, 404), CancellationToken.None);

        // Assert
        Assert.True(result.IsError);
        Assert.Equal(Errors.IncidentNotFound.Code, result.FirstError.Code);
    }

    [Fact]
    public async Task ReturnsError_When_GuardNotAssigned()
    {
        // Arrange
        var dbContext = GetDBContext();
        var incident = SeedValidIncident(dbContext);

        var current = new Mock<ICurrentStaffService>();
        current.SetupGet(s => s.StaffId).Returns(999);

        var svc = new Mock<IIncidentAttachmentService>();
        var handler = new UploadIncidentAttachment.Handler(dbContext, current.Object, svc.Object);

        var file = new Mock<IFormFile>().Object;

        // Act
        var result = await handler.Handle(new UploadIncidentAttachment.Request(file, incident.Id), CancellationToken.None);

        // Assert
        Assert.True(result.IsError);
        Assert.Equal(Errors.IncidentNotAuthorized.Code, result.FirstError.Code);
    }

    [Theory]
    [InlineData(nameof(UploadServiceErrorCodes.InvalidFileType), UploadServiceErrorCodes.InvalidFileType)]
    [InlineData(nameof(UploadServiceErrorCodes.FileIsRequired), UploadServiceErrorCodes.FileIsRequired)]
    [InlineData(nameof(UploadServiceErrorCodes.InvalidFileSize), UploadServiceErrorCodes.InvalidFileSize)]
    [InlineData(nameof(UploadServiceErrorCodes.FailedToUploadFile), UploadServiceErrorCodes.FailedToUploadFile)]
    public async Task ReturnsError_When_ServiceReturns_SpecificError(
            string errorType,
            string expectedCode
    )
    {
        var dbContext = GetDBContext();
        var incident = SeedValidIncident(dbContext);

        var current = new Mock<ICurrentStaffService>();
        current.SetupGet(s => s.StaffId).Returns(incident.AssignedGuardStaffId);

        var svc = new Mock<IIncidentAttachmentService>();

        Error serviceError = errorType switch
        {
            nameof(UploadServiceErrorCodes.InvalidFileType) => UploadServiceError.InvalidFileType,
            nameof(UploadServiceErrorCodes.FileIsRequired) => UploadServiceError.FileIsRequired,
            nameof(UploadServiceErrorCodes.InvalidFileSize) => UploadServiceError.InvalidFileSize(1024),
            nameof(UploadServiceErrorCodes.FailedToUploadFile) => UploadServiceError.FailedToUploadFile("simulated failure"),
            _ => UploadServiceError.FailedToUploadFile("unknown test case")
        };

        svc.Setup(s => s.UploadAttachmentAsync(It.IsAny<IFormFile>(), incident.Id, It.IsAny<CancellationToken>()))
           .ReturnsAsync(serviceError);

        var handler = new UploadIncidentAttachment.Handler(dbContext, current.Object, svc.Object);
        var file = new Mock<IFormFile>().Object;

        // Act
        var result = await handler.Handle(new UploadIncidentAttachment.Request(file, incident.Id), CancellationToken.None);

        // Assert
        Assert.True(result.IsError);
        Assert.Equal(expectedCode, result.FirstError.Code);
    }

    [Fact]
    public async Task ReturnsError_When_ServiceThrows_Exception()
    {
        // Arrange
        var dbContext = GetDBContext();
        var incident = SeedValidIncident(dbContext);

        var current = new Mock<ICurrentStaffService>();
        current.SetupGet(s => s.StaffId).Returns(incident.AssignedGuardStaffId);
        var exceptionMessage = "meow meow meow";

        var svc = new Mock<IIncidentAttachmentService>();
        svc.Setup(s => s.UploadAttachmentAsync(It.IsAny<IFormFile>(), incident.Id, It.IsAny<CancellationToken>()))
           .ThrowsAsync(new Exception(exceptionMessage));

        var handler = new UploadIncidentAttachment.Handler(dbContext, current.Object, svc.Object);

        var file = new Mock<IFormFile>().Object;

        // Act
        var result = await handler.Handle(new UploadIncidentAttachment.Request(file, incident.Id), CancellationToken.None);

        // Assert
        Assert.True(result.IsError);
        Assert.Equal(exceptionMessage, result.FirstError.Description);
    }

    [Fact]
    public async Task Persists_Attachment_On_Success()
    {
        // Arrange
        var dbContext = GetDBContext();
        var incident = SeedValidIncident(dbContext);

        var current = new Mock<ICurrentStaffService>();
        current.SetupGet(s => s.StaffId).Returns(incident.AssignedGuardStaffId);

        var svc = new Mock<IIncidentAttachmentService>();
        var uploadResp = new IncidentAttachmentUploadResponse
        {
            AttachmentName = "photo_abc123",
            AttachmentExtension = ".png"
        };
        svc.Setup(s => s.UploadAttachmentAsync(It.IsAny<IFormFile>(), incident.Id, It.IsAny<CancellationToken>()))
           .ReturnsAsync(uploadResp);

        var handler = new UploadIncidentAttachment.Handler(dbContext, current.Object, svc.Object);

        var file = new Mock<IFormFile>().Object;

        // Act
        var result = await handler.Handle(new UploadIncidentAttachment.Request(file, incident.Id), CancellationToken.None);

        // Assert
        Assert.False(result.IsError);
        Assert.Equal(Unit.Value, result.Value);

        var saved = dbContext.IncidentAttachments.AsNoTracking().Single();
        Assert.Equal(incident.Id, saved.IncidentId);
        Assert.Equal(uploadResp.AttachmentName, saved.AttachmentName);
        Assert.Equal(uploadResp.AttachmentExtension, saved.AttachmentExtension);
        Assert.True(saved.UploadedUtc <= DateTime.UtcNow);
    }
}
