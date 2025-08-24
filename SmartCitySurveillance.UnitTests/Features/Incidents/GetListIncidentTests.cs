using SmartCitySurveillance.Core.Features.Incidents;
using SmartCitySurveillance.Models.Incidents;

namespace SmartCitySurveillance.UnitTests.Features.Incidents;

public class GetListIncidents_Endpoints_Tests
{
    [Fact]
    public async Task GetList_ReturnsOk_With_IncidentDTOs()
    {
        // Arrange
        var endpoint = new GetListIncidents.Endpoint();
        var dto1 = new IncidentDTO { Id = 1 };
        var dto2 = new IncidentDTO { Id = 2 };
        var list = new List<IncidentDTO> { dto1, dto2 };
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.IsAny<GetListIncidents.Request>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(list);

        // Act
        var result = await endpoint.GetListIncidentsAsync(sender.Object);

        // Assert
        var ok = Assert.IsType<Ok<IEnumerable<IncidentDTO>>>(result);
        Assert.Collection(ok.Value!,
            x => Assert.Equal(1, x.Id),
            x => Assert.Equal(2, x.Id));
    }

    [Fact]
    public async Task GetList_ReturnsBadRequest_OnError()
    {
        // Arrange
        var endpoint = new GetListIncidents.Endpoint();
        var err = Error.Failure(description: "Failed to get incidents");
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.IsAny<GetListIncidents.Request>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(err);

        // Act
        var result = await endpoint.GetListIncidentsAsync(sender.Object);

        // Assert
        var bad = Assert.IsType<BadRequest<ProblemDetails>>(result);
        Assert.NotNull(bad.Value);
        Assert.Equal(StatusCodes.Status400BadRequest, bad.Value.Status);
        Assert.Equal("Bad Request", bad.Value.Title);
        Assert.Equal("Failed to get incidents", bad.Value.Detail);
    }
}

public class GetListIncidents_Handlers_Tests
{
    public class GetListIncidents_Handler_Tests : TestBase
    {
        [Fact]
        public async Task Operator_Gets_All_Incidents_Ordered_By_CreatedUtc()
        {
            // Arrange
            var dbContext = GetDBContext();
            var incidents = SeedValidIncidents(dbContext);

            var currentStaffService = new Mock<ICurrentStaffService>();
            currentStaffService.SetupGet(s => s.IsOperatorStaff).Returns(true);

            var handler = new GetListIncidents.Handler(dbContext, currentStaffService.Object);

            // Act
            var result = await handler.Handle(new GetListIncidents.Request(), CancellationToken.None);

            // Assert
            Assert.False(result.IsError);
            var items = result.Value.ToList();
            Assert.Equal(incidents.Count, items.Count);
            Assert.True(items.Zip(items.Skip(1), (a, b) => a.CreatedUtc <= b.CreatedUtc).All(x => x));
        }

        [Fact]
        public async Task SecurityGuard_GetsOnly_AssignedIncidents()
        {
            // Arrange
            var dbContext = GetDBContext();
            var incidents = SeedValidIncidents(dbContext);
            var guardId = incidents.First().AssignedGuardStaffId;

            var currentStaffService = new Mock<ICurrentStaffService>();
            currentStaffService.SetupGet(s => s.StaffId).Returns(guardId);
            currentStaffService.SetupGet(s => s.IsOperatorStaff).Returns(false);

            var handler = new GetListIncidents.Handler(dbContext, currentStaffService.Object);

            // Act
            var result = await handler.Handle(new GetListIncidents.Request(), CancellationToken.None);

            // Assert
            Assert.False(result.IsError);
            var items = result.Value.ToList();
            Assert.Equal(incidents.Where(x => x.AssignedGuardStaffId == guardId).Count(), items.Count);
            Assert.All(items, i => Assert.Equal(guardId, i.AssignedGuardStaffId));
        }

        [Fact]
        public async Task GuardWithNoAssignments_Gets_EmptyList()
        {
            // Arrange
            var dbContext = GetDBContext();
            var incidents = SeedValidIncidents(dbContext);
            var invalidGuardId = 999;

            var currentStaffService = new Mock<ICurrentStaffService>();
            currentStaffService.SetupGet(s => s.StaffId).Returns(invalidGuardId);
            currentStaffService.SetupGet(s => s.IsOperatorStaff).Returns(false);

            var handler = new GetListIncidents.Handler(dbContext, currentStaffService.Object);

            // Act
            var result = await handler.Handle(new GetListIncidents.Request(), CancellationToken.None);

            // Assert
            Assert.False(result.IsError);
            Assert.Empty(result.Value);
        }
    }
}
