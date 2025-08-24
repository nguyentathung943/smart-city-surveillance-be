using SmartCitySurveillance.Core.Features.Incidents;
using SmartCitySurveillance.Models.Incidents;
using UploadServiceError = SmartCitySurveillance.Core.Services.IncidentAttachmentService.ScopeErrors;
using UploadServiceErrorCodes = SmartCitySurveillance.Core.Services.IncidentAttachmentService.ScopeErrorCodes;

namespace SmartCitySurveillance.UnitTests.Features.Incidents;

public class GetIncidentAttachment_Endpoint_Tests
{
    [Fact]
    public async Task GetByAttachmentId_ReturnsOk_File()
    {
        // Arrange
        var endpoint = new GetAttachmentById.Endpoint();
        var fileStreamResponse = GetFileStreamResponse();

        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.IsAny<GetAttachmentById.Request>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(fileStreamResponse);

        // Act
        var result = await endpoint.GetListAttachmentByIncidentIdAsync(attachment: 123, sender: sender.Object);

        // Assert
        var file = Assert.IsType<FileStreamHttpResult>(result);
        Assert.Equal(fileStreamResponse.ContentType, file.ContentType);
    }

    [Fact]
    public async Task GetByAttachmentId_ReturnsBadRequest_OnError()
    {
        // Arrange
        var endpoint = new GetAttachmentById.Endpoint();

        var err = Error.Failure(description: "Attachment not found");
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.IsAny<GetAttachmentById.Request>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(err);

        // Act
        var result = await endpoint.GetListAttachmentByIncidentIdAsync(attachment: 999, sender: sender.Object);

        // Assert
        var bad = Assert.IsType<BadRequest<ProblemDetails>>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, bad.Value!.Status);
        Assert.Equal("Bad Request", bad.Value.Title);
        Assert.Equal("Attachment not found", bad.Value.Detail);
    }

    GetIncidentAttachmentFileStreamResponse GetFileStreamResponse()
    {
        return new GetIncidentAttachmentFileStreamResponse
        {
            FileStream = new MemoryStream(new byte[] { 1, 2, 3, 4 }),
            ContentType = "application/octet-stream"
        };
    }
}

public class GetAttachmentById_Handler_Tests : TestBase
{
    [Fact]
    public async Task ReturnsError_When_AttachmentNotFound()
    {
        // Arrange
        var dbContext = GetDBContext();
        var current = new Mock<ICurrentStaffService>();
        var attachSvc = new Mock<IIncidentAttachmentService>();
        var handler = new GetAttachmentById.Handler(dbContext, current.Object, attachSvc.Object);

        // Act
        var result = await handler.Handle(new GetAttachmentById.Request(AttachmentId: 999), CancellationToken.None);

        // Assert
        Assert.True(result.IsError);
        Assert.Equal(Errors.AttachmentNotFound.Code, result.FirstError.Code);
    }

    [Fact]
    public async Task Operator_CanDownload_Attachment()
    {
        // Arrange
        var dbContext = GetDBContext();
        var attachment = SeedValidIncidentAttachment(dbContext);
        var fileStreamResponse = GetFileStreamResponse();

        var current = new Mock<ICurrentStaffService>();
        current.SetupGet(s => s.IsOperatorStaff).Returns(true);

        var attachSvc = new Mock<IIncidentAttachmentService>();
        attachSvc.Setup(s => s.GetAttachmentFileStreamAsync(It.IsAny<IncidentAttachment>()))
                 .ReturnsAsync(fileStreamResponse);

        var handler = new GetAttachmentById.Handler(dbContext, current.Object, attachSvc.Object);

        // Act
        var result = await handler.Handle(new GetAttachmentById.Request(attachment.Id), CancellationToken.None);

        // Assert
        Assert.False(result.IsError);
        Assert.NotNull(result.Value.FileStream);
        Assert.Equal(fileStreamResponse.ContentType, result.Value.ContentType);
    }

    [Fact]
    public async Task Handle_GuardAssigned_CanDownload()
    {
        // Arrange
        var dbContext = GetDBContext();
        var attachment = SeedValidIncidentAttachment(dbContext);

        var current = new Mock<ICurrentStaffService>();
        current.SetupGet(s => s.IsOperatorStaff).Returns(false);
        current.SetupGet(s => s.StaffId).Returns(attachment.Incident.AssignedGuardStaffId);

        var fileStreamResponse = GetFileStreamResponse(); 
        var attachSvc = new Mock<IIncidentAttachmentService>();
        attachSvc.Setup(s => s.GetAttachmentFileStreamAsync(It.IsAny<IncidentAttachment>()))
                 .ReturnsAsync(fileStreamResponse);

        var handler = new GetAttachmentById.Handler(dbContext, current.Object, attachSvc.Object);

        // Act
        var result = await handler.Handle(new GetAttachmentById.Request(attachment.Id), CancellationToken.None);

        // Assert
        Assert.False(result.IsError);
        Assert.NotNull(result.Value.FileStream);
        Assert.Equal(fileStreamResponse.ContentType, result.Value.ContentType);
    }

    [Fact]
    public async Task Handle_GuardNotAssigned_ReturnsNotAuthorized()
    {
        // Arrange
        var dbContext = GetDBContext();
        var attachment = SeedValidIncidentAttachment(dbContext);

        var current = new Mock<ICurrentStaffService>();
        current.SetupGet(s => s.IsOperatorStaff).Returns(false);
        current.SetupGet(s => s.StaffId).Returns(999);

        var attachSvc = new Mock<IIncidentAttachmentService>();

        var handler = new GetAttachmentById.Handler(dbContext, current.Object, attachSvc.Object);

        // Act
        var result = await handler.Handle(new GetAttachmentById.Request(attachment.Id), CancellationToken.None);

        // Assert
        Assert.True(result.IsError);
        Assert.Equal(Errors.AttachmentNotAuthorized.Code, result.FirstError.Code);
        attachSvc.Verify(s => s.GetAttachmentFileStreamAsync(It.IsAny<IncidentAttachment>()), Times.Never);
    }

    [Theory]
    [InlineData(nameof(UploadServiceErrorCodes.AttachmentNotFound), UploadServiceErrorCodes.AttachmentNotFound)]
    [InlineData(nameof(UploadServiceErrorCodes.FailedToGetFile), UploadServiceErrorCodes.FailedToGetFile)]
    public async Task Handle_ServiceReturnsError_PropagatesError(
        string errorType,
        string expectedCode
    )
    {
        // Arrange
        var dbContext = GetDBContext();
        var attachment = SeedValidIncidentAttachment(dbContext);

        var current = new Mock<ICurrentStaffService>();
        current.SetupGet(s => s.IsOperatorStaff).Returns(false);
        current.SetupGet(s => s.StaffId).Returns(attachment.Incident.AssignedGuardStaffId);

        Error serviceError = errorType switch
        {
            nameof(UploadServiceErrorCodes.AttachmentNotFound) => UploadServiceError.AttachmentNotFound,
            nameof(UploadServiceErrorCodes.FailedToGetFile) => UploadServiceError.FailedToGetFile("simulated failure"),
            _ => UploadServiceError.FailedToGetFile("IO failure")
        };

        var attachSvc = new Mock<IIncidentAttachmentService>();
        attachSvc.Setup(s => s.GetAttachmentFileStreamAsync(It.IsAny<IncidentAttachment>()))
                 .ReturnsAsync(serviceError);

        var handler = new GetAttachmentById.Handler(dbContext, current.Object, attachSvc.Object);

        // Act
        var result = await handler.Handle(new GetAttachmentById.Request(attachment.Id), CancellationToken.None);

        // Assert
        Assert.True(result.IsError);
        Assert.Equal(expectedCode, result.FirstError.Code);
    }

    GetIncidentAttachmentFileStreamResponse GetFileStreamResponse()
    {
        return new GetIncidentAttachmentFileStreamResponse
        {
            FileStream = new MemoryStream(new byte[] { 1, 2, 3, 4 }),
            ContentType = "application/octet-stream"
        };
    }
}
