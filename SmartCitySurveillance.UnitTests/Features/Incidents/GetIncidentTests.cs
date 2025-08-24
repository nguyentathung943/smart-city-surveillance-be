using SmartCitySurveillance.Core.Features.Incidents;
using SmartCitySurveillance.Models.Incidents;

namespace SmartCitySurveillance.UnitTests.Features.Incidents;

public class GetIncident_Endpoints_Tests
{
    [Fact]
    public async Task GetById_ReturnsOk_With_IncidentDTO()
    {
        // Arrange
        var endpoint = new GetIncidentById.Endpoint();
        var incidentId = 1001;

        var dto = new IncidentDTO
        {
            Id = incidentId,
        };

        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<GetIncidentById.Request>(r => r.IncidentId == incidentId),
                                 It.IsAny<CancellationToken>()))
              .ReturnsAsync(dto);

        // Act
        var result = await endpoint.GetIncidentByIdAsync(incidentId, sender.Object);

        // Assert
        var ok = Assert.IsType<Ok<IncidentDTO>>(result);
        Assert.NotNull(ok.Value);
        Assert.Equal(incidentId, ok.Value.Id);
    }

    [Fact]
    public async Task GetById_ReturnsBadRequest_OnError()
    {
        // Arrange
        var endpoint = new GetIncidentById.Endpoint();
        var incidentId = 9999;

        var err = Error.NotFound(description: "Incident not found");
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<GetIncidentById.Request>(r => r.IncidentId == incidentId),
                                 It.IsAny<CancellationToken>()))
              .ReturnsAsync(err);

        // Act
        var result = await endpoint.GetIncidentByIdAsync(incidentId, sender.Object);

        // Assert
        var bad = Assert.IsType<BadRequest<ProblemDetails>>(result);
        Assert.NotNull(bad.Value);
        Assert.Equal(StatusCodes.Status400BadRequest, bad.Value.Status);
        Assert.Equal("Bad Request", bad.Value.Title);
        Assert.Equal("Incident not found", bad.Value.Detail);
    }
}

public class GetIncident_Handlers_Tests
{
    public class GetIncidentById_Handler_Tests : TestBase
    {
        [Fact]
        public async Task GetById_ReturnsError_When_IncidentNotFound()
        {
            // Arrange
            var db = GetDBContext();

            var current = new Mock<ICurrentStaffService>();
            current.SetupGet(s => s.IsOperatorStaff).Returns(true);

            var handler = new GetIncidentById.Handler(db, current.Object);

            // Act
            var result = await handler.Handle(new GetIncidentById.Request(9999), CancellationToken.None);

            // Assert
            Assert.True(result.IsError);
            Assert.Equal(result.FirstError.Code, Errors.IncidentNotFound.Code);
        }

        [Fact]
        public async Task GetById_Operator_CanViewAnyIncident()
        {
            // Arrange
            var dbContext = GetDBContext();
            var incident = SeedValidIncident(dbContext);

            var current = new Mock<ICurrentStaffService>();
            current.SetupGet(s => s.IsOperatorStaff).Returns(true);

            var handler = new GetIncidentById.Handler(dbContext, current.Object);

            // Act
            var result = await handler.Handle(new GetIncidentById.Request(incident.Id), CancellationToken.None);

            // Assert
            Assert.False(result.IsError);
            Assert.Equal(incident.Id, result.Value.Id);
        }

        [Fact]
        public async Task GetById_GuardAssigned_CanView()
        {
            // Arrange
            var dbContext = GetDBContext();
            var incident = SeedValidIncident(dbContext);

            var current = new Mock<ICurrentStaffService>();
            current.SetupGet(s => s.IsOperatorStaff).Returns(false);
            current.SetupGet(s => s.StaffId).Returns(incident.AssignedGuardStaffId);

            var handler = new GetIncidentById.Handler(dbContext, current.Object);

            // Act
            var result = await handler.Handle(new GetIncidentById.Request(incident.Id), CancellationToken.None);

            // Assert
            Assert.False(result.IsError);
            Assert.Equal(incident.Id, result.Value.Id);
        }

        [Fact]
        public async Task GetById_GuardNotAssigned_CannotView()
        {
            // Arrange
            var dbContext = GetDBContext();
            var incident = SeedValidIncident(dbContext);

            var current = new Mock<ICurrentStaffService>();
            current.SetupGet(s => s.IsOperatorStaff).Returns(false);
            current.SetupGet(s => s.StaffId).Returns(999);

            var handler = new GetIncidentById.Handler(dbContext, current.Object);

            // Act
            var result = await handler.Handle(new GetIncidentById.Request(incident.Id), CancellationToken.None);

            // Assert
            Assert.True(result.IsError);
            Assert.Equal(result.FirstError.Code, Errors.IncidentNotAuthorized.Code);
        }
    }
}
