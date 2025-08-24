using SmartCitySurveillance.Core.Features.Facility;
using SmartCitySurveillance.Models.Facilities;

namespace SmartCitySurveillance.UnitTests.Features.Facilities;

public class GetListFacilities_Endpoint_Tests
{
    [Fact]
    public async Task ReturnsOk_With_List()
    {
        // Arrange
        var endpoint = new GetListFacilities.Endpoint();

        var facilities = GetFacilityDTOs();

        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.IsAny<GetListFacilities.Request>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(facilities);

        // Act
        var result = await endpoint.GetListFacilitiesAsync(sender.Object);

        // Assert
        var ok = Assert.IsType<Ok<IEnumerable<FacilityDTO>>>(result);
        Assert.NotNull(ok.Value);
        Assert.Equal(facilities.Count(), ok.Value.Count());
    }

    [Fact]
    public async Task ReturnsBadRequest_On_Error()
    {
        // Arrange
        var endpoint = new GetListFacilities.Endpoint();

        var sender = new Mock<ISender>();
        var validationError = Errors.ValidationError("Something went wrong");
        sender.Setup(s => s.Send(It.IsAny<GetListFacilities.Request>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(validationError);

        // Act
        var result = await endpoint.GetListFacilitiesAsync(sender.Object);

        // Assert
        var bad = Assert.IsType<BadRequest<ProblemDetails>>(result);
        Assert.NotNull(bad.Value);
        Assert.Equal(StatusCodes.Status400BadRequest, bad.Value.Status);
        Assert.Equal("Bad Request", bad.Value.Title);
        Assert.Equal("Something went wrong", bad.Value.Detail);
    }
}

public class GetListFacilities_Handler_Tests : TestBase
{
    [Fact]
    public async Task ReturnsEmptyList_When_NoFacilities()
    {
        // Arrange
        var dbContext = GetDBContext();
        var handler = new GetListFacilities.Handler(dbContext);

        // Act
        var result = await handler.Handle(new GetListFacilities.Request(), CancellationToken.None);

        // Assert
        Assert.False(result.IsError);
        Assert.Empty(result.Value);
    }

    [Fact]
    public async Task ReturnOk_WithFacilities_OrderedByName()
    {
        // Arrange
        var dbContext = GetDBContext();
        var facilities = SeedFacilities(dbContext);

        var handler = new GetListFacilities.Handler(dbContext);

        // Act
        var result = await handler.Handle(new GetListFacilities.Request(), CancellationToken.None);

        // Assert
        Assert.False(result.IsError);

        var list = result.Value.ToList();
        Assert.Equal(facilities.Count(), list.Count);

        Assert.Equal(facilities[1].Id, list[0].Id);
        Assert.Equal(facilities[1].Name, list[0].Name);

        Assert.Equal(facilities[0].Id, list[1].Id);
        Assert.Equal(facilities[0].Name, list[1].Name);
    }
}
