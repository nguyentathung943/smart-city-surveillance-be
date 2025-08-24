using SmartCitySurveillance.Core.Features.Cameras;
using SmartCitySurveillance.Core.Services;
using SmartCitySurveillance.Models.Cameras;

namespace SmartCitySurveillance.UnitTests.Features.Cameras;

public class GetList_Endpoint_Tests
{
    [Fact]
    public async Task ByFacilityId_ReturnsOk_WithList()
    {
        // Arrange
        var endpoint = new GetListCamerasByFacilityId.Endpoint();
        var facilityId = 101;

        var data = GetCameraDTOs();

        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<GetListCamerasByFacilityId.Request>(r => r.FacilityId == facilityId),
                                 It.IsAny<CancellationToken>()))
              .ReturnsAsync(data);

        // Act
        var result = await endpoint.GetListCameraByFacilityIdAsync(facilityId, sender.Object);

        // Assert
        var ok = Assert.IsType<Ok<IEnumerable<CameraDTO>>>(result);
        Assert.NotNull(ok.Value);
    }

    [Fact]
    public async Task ByFacilityId_ReturnsBadRequest_OnError()
    {
        // Arrange
        var endpoint = new GetListCamerasByFacilityId.Endpoint();
        var facilityId = 999;

        var sender = new Mock<ISender>();
        var returnError = Errors.FacilityNotFound;
        sender.Setup(s => s.Send(It.Is<GetListCamerasByFacilityId.Request>(r => r.FacilityId == facilityId),
                                 It.IsAny<CancellationToken>()))
              .ReturnsAsync(returnError);

        // Act
        var result = await endpoint.GetListCameraByFacilityIdAsync(facilityId, sender.Object);

        // Assert
        var bad = Assert.IsType<BadRequest<ProblemDetails>>(result);
        Assert.NotNull(bad.Value);
        Assert.Equal(StatusCodes.Status400BadRequest, bad.Value.Status);
        Assert.Equal("Bad Request", bad.Value.Title);
        Assert.Equal(returnError.Description, bad.Value.Detail);
    }

    [Fact]
    public async Task ByGuard_ReturnsOk_WithList()
    {
        // Arrange
        var endpoint = new GetListCamerasForGuard.Endpoint();

        var data = new List<CameraDTO>
            {
                new CameraDTO { Id = 10, Name = "Gate",  FacilityId = 101 },
                new CameraDTO { Id = 11, Name = "Lobby", FacilityId = 101 },
            };

        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.IsAny<GetListCamerasForGuard.Request>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(data);

        // Act
        var result = await endpoint.GetListCamerasForGuardAsync(sender.Object);

        // Assert
        var ok = Assert.IsType<Ok<IEnumerable<CameraDTO>>>(result);
        Assert.NotNull(ok.Value);
    }

    [Fact]
    public async Task ByGuard_ReturnsBadRequest_OnError()
    {
        // Arrange
        var endpoint = new GetListCamerasForGuard.Endpoint();

        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.IsAny<GetListCamerasForGuard.Request>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(Errors.ValidationError("Some guard-related validation error"));

        // Act
        var result = await endpoint.GetListCamerasForGuardAsync(sender.Object);

        // Assert
        var bad = Assert.IsType<BadRequest<ProblemDetails>>(result);
        Assert.NotNull(bad.Value);
        Assert.Equal(StatusCodes.Status400BadRequest, bad.Value.Status);
        Assert.Equal("Bad Request", bad.Value.Title);
        Assert.Equal("Some guard-related validation error", bad.Value.Detail);
    }
}

public class GetList_Handler_Tests : TestBase
{
    [Fact]
    public async Task GetByFacilityId_ReturnError_When_FacilityNotFound()
    {
        // Arrange
        var db = GetDBContext();
        var handler = new GetListCamerasByFacilityId.Handler(db);

        var req = new GetListCamerasByFacilityId.Request(FacilityId: 999);

        // Act
        var result = await handler.Handle(req, CancellationToken.None);

        // Assert
        Assert.True(result.IsError);
    }

    [Fact]
    public async Task GetByFacilityId_ReturnList()
    {
        // Arrange
        var dbContext = GetDBContext();
        var cameras = SeedCameras(dbContext);

        var facilityId = cameras[0].FacilityId;

        var handler = new GetListCamerasByFacilityId.Handler(dbContext);
        var req = new GetListCamerasByFacilityId.Request(FacilityId: facilityId);

        // Act
        var result = await handler.Handle(req, CancellationToken.None);

        // Assert
        Assert.False(result.IsError);

        var list = result.Value.ToList();
        var cameraByFacilityCount = cameras.Where(c => c.FacilityId == facilityId).Count();
        Assert.Equal(cameraByFacilityCount, list.Count);
    }

    [Fact]
    public async Task ByGuard_ReturnEmpty_WhenNoCamerasAssigned()
    {
        // Arrange
        var db = GetDBContext();
        var staff = SeedStaff(db, GuardWithoutCamera);

        var currentStaff = new Mock<ICurrentStaffService>();
        currentStaff.SetupGet(s => s.StaffId).Returns(staff.Id);

        var handler = new GetListCamerasForGuard.Handler(db, currentStaff.Object);

        // Act
        var result = await handler.Handle(new GetListCamerasForGuard.Request(), CancellationToken.None);

        // Assert
        Assert.False(result.IsError);
        Assert.Empty(result.Value);
    }

    [Fact]
    public async Task ByGuard_ReturnsAssignedCameras_OrderedByCameraName()
    {
        // Arrange
        var dbContext = GetDBContext();
        var staffCameras = SeedValidGuardWithCameras(dbContext);

        var currentStaff = new Mock<ICurrentStaffService>();
        currentStaff.SetupGet(s => s.StaffId).Returns(staffCameras.First().StaffId);

        var handler = new GetListCamerasForGuard.Handler(dbContext, currentStaff.Object);

        // Act
        var result = await handler.Handle(new GetListCamerasForGuard.Request(), CancellationToken.None);

        // Assert
        Assert.False(result.IsError);

        var list = result.Value.ToList();
        Assert.Equal(staffCameras.Count, list.Count);

        Assert.Equal(staffCameras[0].Camera.Name, list[0].Name);
        Assert.Equal(staffCameras[1].Camera.Name, list[1].Name);
    }
}
