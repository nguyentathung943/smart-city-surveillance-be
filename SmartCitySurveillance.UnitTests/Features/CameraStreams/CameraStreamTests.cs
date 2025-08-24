using SmartCitySurveillance.Core.Features.CameraStreams;
using SmartCitySurveillance.Core.Services;

namespace SmartCitySurveillance.UnitTests.Features.CameraStreams;

public class CameraStream_Endpoint_Tests
{
    [Fact]
    public async Task ServeStream_ReturnsPhysicalFile_OnSuccess()
    {
        // Arrange
        var endpoint = new ServeStream.Endpoint();
        var cameraId = 301;
        var path = "/tmp/dummy.ts";

        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<ServeStream.Request>(r => r.CameraId == cameraId), It.IsAny<CancellationToken>()))
              .ReturnsAsync(path);

        // Act
        var result = await endpoint.ServeCameraStreamAsync(cameraId, sender.Object);

        // Assert
        var file = Assert.IsType<PhysicalFileHttpResult>(result);
        Assert.Equal("video/mp2t", file.ContentType);
        Assert.True(file.EnableRangeProcessing);
        Assert.Equal(path, file.FileName);
    }

    [Fact]
    public async Task ServeStream_ReturnsBadRequest_OnError()
    {
        // Arrange
        var endpoint = new ServeStream.Endpoint();
        var cameraId = 999;

        var returnError = Errors.CameraNotFound;
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<ServeStream.Request>(r => r.CameraId == cameraId), It.IsAny<CancellationToken>()))
              .ReturnsAsync(returnError);

        // Act
        var result = await endpoint.ServeCameraStreamAsync(cameraId, sender.Object);

        // Assert
        var bad = Assert.IsType<BadRequest<ProblemDetails>>(result);
        Assert.NotNull(bad.Value);
        Assert.Equal(StatusCodes.Status400BadRequest, bad.Value.Status);
        Assert.Equal("Bad Request", bad.Value.Title);
        Assert.Equal(returnError.Description, bad.Value.Detail);
    }

    [Fact]
    public async Task ServeStreamSegment_ReturnsPhysicalFile_OnSuccess()
    {
        // Arrange
        var endpoint = new ServeStreamSegment.Endpoint();
        var cameraId = 301;
        var segment = "segment0001.ts";
        var path = "/tmp/segment0001.ts";

        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<ServeStreamSegment.Request>(r => r.CameraId == cameraId && r.SegmentName == segment),
                                 It.IsAny<CancellationToken>()))
              .ReturnsAsync(path);

        // Act
        var result = await endpoint.ServeCameraStreamAsync(cameraId, segment, sender.Object);

        // Assert
        var file = Assert.IsType<PhysicalFileHttpResult>(result);
        Assert.Equal("video/mp2t", file.ContentType);
        Assert.True(file.EnableRangeProcessing);
        Assert.Equal(path, file.FileName);
    }

    [Fact]
    public async Task ServeStreamSegment_ReturnsBadRequest_OnError()
    {
        // Arrange
        var endpoint = new ServeStreamSegment.Endpoint();
        var cameraId = 301;
        var segment = "missing.ts";

        var returnError = ServeStreamSegment.ScopeErrors.StreamResourceNotFound;
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.IsAny<ServeStreamSegment.Request>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(returnError);

        // Act
        var result = await endpoint.ServeCameraStreamAsync(cameraId, segment, sender.Object);

        // Assert
        var bad = Assert.IsType<BadRequest<ProblemDetails>>(result);
        Assert.NotNull(bad.Value);
        Assert.Equal(StatusCodes.Status400BadRequest, bad.Value.Status);
        Assert.Equal("Bad Request", bad.Value.Title);
        Assert.Equal(returnError.Description, bad.Value.Detail);
    }
}

public class CameraStream_Handler_Tests : TestBase
{
    [Fact]
    public async Task ServeStream_ReturnsError_When_CameraNotFound()
    {
        // Arrange
        var dbContext = GetDBContext();

        var current = new Mock<ICurrentStaffService>();
        current.SetupGet(s => s.IsOperatorStaff).Returns(true);

        var url = new Mock<ICameraStreamUrlBuilderService>();
        url.Setup(s => s.BuildAbsolute(It.IsAny<Models.Cameras.CameraDTO>()))
           .Returns(string.Empty);

        var handler = new ServeStream.Handler(dbContext, current.Object, url.Object);

        // Act
        var result = await handler.Handle(new ServeStream.Request(999), CancellationToken.None);

        // Assert
        Assert.True(result.IsError);
        Assert.Equal(result.FirstError.Code, Errors.CameraNotFound.Code);
    }

    [Fact]
    public async Task ServeStream_Succeeds_WhenFileExists()
    {
        // Arrange
        var dbContext = GetDBContext();
        var staffCamera = SeedValidGuardWithCamera(dbContext);

        var tempPath = Path.Combine(Path.GetTempPath(), $"stream_{Guid.NewGuid()}.ts");
        File.WriteAllText(tempPath, "dummy-ts");
        try
        {
            var current = new Mock<ICurrentStaffService>();
            current.SetupGet(s => s.IsOperatorStaff).Returns(true);

            var url = new Mock<ICameraStreamUrlBuilderService>();
            url.Setup(s => s.BuildAbsolute(It.IsAny<Models.Cameras.CameraDTO>()))
               .Returns(tempPath);

            var handler = new ServeStream.Handler(dbContext, current.Object, url.Object);

            // Act
            var result = await handler.Handle(new ServeStream.Request(staffCamera.CameraId), CancellationToken.None);

            // Assert
            Assert.False(result.IsError);
            Assert.Equal(tempPath, result.Value);
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }

    [Fact]
    public async Task ServeStream_ReturnsNotAuthorized_WhenGuardNotAssigned()
    {
        // Arrange
        var dbContext = GetDBContext();
        var staffCamera = SeedValidGuardWithCamera(dbContext);

        var current = new Mock<ICurrentStaffService>();
        current.SetupGet(s => s.IsOperatorStaff).Returns(false);
        current.SetupGet(s => s.StaffId).Returns(999);

        var url = new Mock<ICameraStreamUrlBuilderService>();
        url.Setup(s => s.BuildAbsolute(It.IsAny<Models.Cameras.CameraDTO>()))
           .Returns(string.Empty);

        var handler = new ServeStream.Handler(dbContext, current.Object, url.Object);

        // Act
        var result = await handler.Handle(new ServeStream.Request(staffCamera.CameraId), CancellationToken.None);

        // Assert
        Assert.True(result.IsError);
        Assert.Equal(result.FirstError.Code, Errors.CameraNotAuthorized.Code);
    }

    [Fact]
    public async Task ServeStream_ReturnsSuccees_WhenFileExists()
    {
        // Arrange: seed Facility + Camera + Guard + StaffCamera
        var dbContext = GetDBContext();
        var staffCamera = SeedValidGuardWithCamera(dbContext);

        var tempPath = Path.Combine(Path.GetTempPath(), $"stream_{Guid.NewGuid()}.ts");
        File.WriteAllText(tempPath, "dummy-ts");
        try
        {
            var current = new Mock<ICurrentStaffService>();
            current.SetupGet(s => s.IsOperatorStaff).Returns(false);
            current.SetupGet(s => s.StaffId).Returns(staffCamera.StaffId);

            var url = new Mock<ICameraStreamUrlBuilderService>();
            url.Setup(s => s.BuildAbsolute(It.IsAny<Models.Cameras.CameraDTO>()))
               .Returns(tempPath);

            var handler = new ServeStream.Handler(dbContext, current.Object, url.Object);

            // Act
            var result = await handler.Handle(new ServeStream.Request(staffCamera.CameraId), CancellationToken.None);

            // Assert
            Assert.False(result.IsError);
            Assert.Equal(tempPath, result.Value);
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }

    [Fact]
    public async Task ServeStream_ReturnsStreamResourceNotFound_WhenFileMissing()
    {
        // Arrange
        var dbContext = GetDBContext();
        var staffCamera = SeedValidGuardWithCamera(dbContext);

        var current = new Mock<ICurrentStaffService>();
        current.SetupGet(s => s.IsOperatorStaff).Returns(true);

        var missingPath = Path.Combine(Path.GetTempPath(), $"missing_{Guid.NewGuid()}.ts");
        if (File.Exists(missingPath)) File.Delete(missingPath);

        var url = new Mock<ICameraStreamUrlBuilderService>();
        url.Setup(s => s.BuildAbsolute(It.IsAny<Models.Cameras.CameraDTO>()))
           .Returns(missingPath);

        var handler = new ServeStream.Handler(dbContext, current.Object, url.Object);

        // Act
        var result = await handler.Handle(new ServeStream.Request(staffCamera.CameraId), CancellationToken.None);

        // Assert
        Assert.True(result.IsError);
        Assert.Equal(ServeStream.ScopeErrorCodes.StreamResourceNotFound, result.FirstError.Code);
    }

    [Fact]
    public async Task ServeStreamSegment_ReturnsSuccess_WhenFileExists()
    {
        // Arrange
        var dbContext = GetDBContext();
        var staffCamera = SeedValidGuardWithCamera(dbContext);

        var segment = "seg_0001.ts";
        var tempPath = Path.Combine(Path.GetTempPath(), $"seg_{Guid.NewGuid()}.ts");
        File.WriteAllText(tempPath, "dummy-ts");
        try
        {
            var current = new Mock<ICurrentStaffService>();
            current.SetupGet(s => s.IsOperatorStaff).Returns(true);

            var url = new Mock<ICameraStreamUrlBuilderService>();
            url.Setup(s => s.BuildSegmentPath(It.IsAny<Models.Cameras.CameraDTO>(), segment))
               .Returns(tempPath);

            var handler = new ServeStreamSegment.Handler(dbContext, current.Object, url.Object);

            // Act
            var result = await handler.Handle(new ServeStreamSegment.Request(staffCamera.CameraId, segment), CancellationToken.None);

            // Assert
            Assert.False(result.IsError);
            Assert.Equal(tempPath, result.Value);
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }

    [Fact]
    public async Task ServeStreamSegment_ReturnsStreamResourceNotFound_WhenFileMissing()
    {
        // Arrange
        var dbContext = GetDBContext();
        var staffCamera = SeedValidGuardWithCamera(dbContext);

        var segment = "seg_404.ts";
        var missing = Path.Combine(Path.GetTempPath(), $"missing_{Guid.NewGuid()}.ts");
        if (File.Exists(missing)) File.Delete(missing);

        var current = new Mock<ICurrentStaffService>();
        current.SetupGet(s => s.IsOperatorStaff).Returns(true);

        var url = new Mock<ICameraStreamUrlBuilderService>();
        url.Setup(s => s.BuildSegmentPath(It.IsAny<Models.Cameras.CameraDTO>(), segment))
           .Returns(missing);

        var handler = new ServeStreamSegment.Handler(dbContext, current.Object, url.Object);

        // Act
        var result = await handler.Handle(new ServeStreamSegment.Request(staffCamera.CameraId, segment), CancellationToken.None);

        // Assert
        Assert.True(result.IsError);
        Assert.Equal(ServeStreamSegment.ScopeErrorCodes.StreamResourceNotFound, result.FirstError.Code);
    }

    [Fact]
    public async Task ServeStreamSegment_ReturnsNotAuthorized_WhenGuardNotAssigned()
    {
        // Arrange
        var dbContext = GetDBContext();
        var staffCamera = SeedValidGuardWithCamera(dbContext);

        var current = new Mock<ICurrentStaffService>();
        current.SetupGet(s => s.IsOperatorStaff).Returns(false);
        current.SetupGet(s => s.StaffId).Returns(999);

        var url = new Mock<ICameraStreamUrlBuilderService>();
        url.Setup(s => s.BuildSegmentPath(It.IsAny<Models.Cameras.CameraDTO>(), "seg.ts"))
           .Returns("/tmp/doesnotmatter.ts");

        var handler = new ServeStreamSegment.Handler(dbContext, current.Object, url.Object);

        // Act
        var result = await handler.Handle(new ServeStreamSegment.Request(staffCamera.CameraId, "seg.ts"), CancellationToken.None);

        // Assert
        Assert.True(result.IsError);
    }

    [Fact]
    public async Task ServeStreamSegment_ReturnsSucceeds_WhenFileExists()
    {
        // Arrange
        var dbContext = GetDBContext();
        var staffCamera = SeedValidGuardWithCamera(dbContext);

        var segment = "seg_ok.ts";
        var tempPath = Path.Combine(Path.GetTempPath(), $"seg_{Guid.NewGuid()}.ts");
        File.WriteAllText(tempPath, "dummy-ts");
        try
        {
            var current = new Mock<ICurrentStaffService>();
            current.SetupGet(s => s.IsOperatorStaff).Returns(false);
            current.SetupGet(s => s.StaffId).Returns(staffCamera.StaffId);

            var url = new Mock<ICameraStreamUrlBuilderService>();
            url.Setup(s => s.BuildSegmentPath(It.IsAny<Models.Cameras.CameraDTO>(), segment))
               .Returns(tempPath);

            var handler = new ServeStreamSegment.Handler(dbContext, current.Object, url.Object);

            // Act
            var result = await handler.Handle(new ServeStreamSegment.Request(staffCamera.CameraId, segment), CancellationToken.None);

            // Assert
            Assert.False(result.IsError);
            Assert.Equal(tempPath, result.Value);
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }
}
