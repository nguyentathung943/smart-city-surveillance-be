using SmartCitySurveillance.Core.Features.Authentication;
using SmartCitySurveillance.Models.Authentication;

namespace SmartCitySurveillance.UnitTests.Features.Authentication;

public class AuthenticationStaff_Endpoint_Tests
{
    [Fact]
    public async Task ReturnsOk_When_SenderSucceeds()
    {
        // Arrange
        var endpoint = new AuthenticateStaff.Endpoint();

        var cmd = new AuthenticateStaff.AuthenticateStaffCommand
        {
            StaffNumber = "OP201"
        };

        var token = new AuthenticationResponseDTO { AccessToken = "test.jwt.token" };
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(cmd, It.IsAny<CancellationToken>()))
              .ReturnsAsync(token);

        // Act
        var result = await endpoint.AuthenticateStaffAsync(cmd, sender.Object);

        // Assert
        var okResult = Assert.IsType<Ok<AuthenticationResponseDTO>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal("test.jwt.token", okResult.Value.AccessToken);
    }

    [Fact]
    public async Task Returns_BadRequest_When_Sender_Returns_Error()
    {
        // Arrange
        var endpoint = new AuthenticateStaff.Endpoint();

        var cmd = new AuthenticateStaff.AuthenticateStaffCommand
        {
            StaffNumber = ""
        };

        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(cmd, It.IsAny<CancellationToken>()))
              .ReturnsAsync(Errors.StaffNotFound);

        // Act
        var result = await endpoint.AuthenticateStaffAsync(cmd, sender.Object);

        // Assert
        var badResult = Assert.IsType<BadRequest<ProblemDetails>>(result);
        Assert.NotNull(badResult.Value);
        Assert.Equal(Errors.StaffNotFound.Description, badResult.Value.Detail);
        Assert.Equal(StatusCodes.Status400BadRequest, badResult.Value.Status);
    }
}


public class AuthenticateStaff_Handler_Tests : TestBase
{
    private static IOptions<JwtConfigurationOptions> MakeJwtOptions()
        => Options.Create(new JwtConfigurationOptions
        {
            Key = "super-secret-test-key-min-32-chars!",
            Issuer = "test-issuer",
            Audience = "test-audience"
        });

    [Fact]
    public async Task Returns_ValidationError_When_StaffNumber_Empty()
    {
        // Arrange
        var db = GetDBContext();
        var validator = new AuthenticateStaff.Validator();
        var jwt = MakeJwtOptions();

        var handler = new AuthenticateStaff.Handler(db, validator, jwt);
        var cmd = new AuthenticateStaff.AuthenticateStaffCommand
        {
            StaffNumber = string.Empty
        };

        // Act
        var result = await handler.Handle(cmd, default);

        // Assert
        Assert.True(result.IsError);
        Assert.Equal(ErrorCodes.ValidationError, result.FirstError.Code);
    }

    [Fact]
    public async Task Returns_NotFound_When_Staff_Does_Not_Exist()
    {
        // Arrange
        var db = GetDBContext();
        var jwt = MakeJwtOptions();
        var validator = new AuthenticateStaff.Validator();

        var handler = new AuthenticateStaff.Handler(db, validator, jwt);
        var cmd = new AuthenticateStaff.AuthenticateStaffCommand
        {
            StaffNumber = "NOPE999"
        };

        // Act
        var result = await handler.Handle(cmd, default);

        // Assert
        Assert.True(result.IsError);
        Assert.Equal(ErrorCodes.StaffNotFound, result.FirstError.Code);
    }

    [Fact]
    public async Task Returns_Token_When_Staff_Exists_And_Claims_Are_Correct()
    {
        // Arrange
        var db = GetDBContext();
        var staff = SeedStaff(db, Operator);

        var validator = new AuthenticateStaff.Validator();
        var jwt = MakeJwtOptions();
        var handler = new AuthenticateStaff.Handler(db, validator, jwt);
        var cmd = new AuthenticateStaff.AuthenticateStaffCommand
        {
            StaffNumber = staff.StaffNumber
        };

        // Act
        var result = await handler.Handle(cmd, default);

        // Assert
        Assert.False(result.IsError);
        Assert.NotNull(result.Value.AccessToken);
    }
}
