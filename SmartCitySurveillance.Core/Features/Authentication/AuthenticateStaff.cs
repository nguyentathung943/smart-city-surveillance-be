using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SmartCitySurveillance.Models.Authentication;
using System.Security.Claims;
using System.Text;
using System.IdentityModel.Tokens.Jwt;
using SmartCitySurveillance.Models.Options;

namespace SmartCitySurveillance.Core.Features.Authentication;

/// <summary>
/// Authentication for Staff
/// </summary>
public class AuthenticateStaff
{
    public class Endpoint : IEndpoint
    {
        public Task ConfigureEndpoint(IEndpointRouteBuilder app)
        {
            var group = app.AuthenticationGroup();

            group.MapPost("Login", AuthenticateStaffAsync).WithSummary("Authentication for Staff");

            return Task.CompletedTask;
        }

        public async Task<IResult> AuthenticateStaffAsync(AuthenticateStaffCommand command, ISender sender)
        {
            var response = await sender.Send(command);

            var problemDetails = new ProblemDetails
            {
                Title = "Bad Request",
                Status = StatusCodes.Status400BadRequest,
                Detail = response.FirstError.Description
            };

            return response.IsError ? Results.BadRequest(problemDetails) : Results.Ok(response.Value);
        }
    }

    public class AuthenticateStaffCommand : AuthenticationRequestDTO, IRequest<ErrorOr<AuthenticationResponseDTO>> { };

    public class Validator : AbstractValidator<AuthenticateStaffCommand>
    {
        public Validator() 
        {
            RuleFor(c => c.StaffNumber).NotEmpty().WithMessage("Staff Number is required!");
        }  
    }

    public sealed class Handler(
        ApplicationDBContext dbContext,
        IValidator<AuthenticateStaffCommand> validator,
        IOptions<JwtConfigurationOptions> jwtOptions
    ) : IRequestHandler<AuthenticateStaffCommand, ErrorOr<AuthenticationResponseDTO>>
    {
        public async Task<ErrorOr<AuthenticationResponseDTO>> Handle(AuthenticateStaffCommand request, CancellationToken cancellationToken)
        {
            // Validate request
            var validationResult = await validator.ValidateAsync(request, cancellationToken);
            if (!validationResult.IsValid)
                return Errors.ValidationError(validationResult.Errors.First().ErrorMessage);

            // Find staff by StaffNumber
            var staff = await dbContext.Staffs
                .FirstOrDefaultAsync(s => string.Equals(s.StaffNumber, request.StaffNumber), cancellationToken);

            if (staff is null)
                return Errors.StaffNotFound;

            // TODO: Verify Password If needed

            // Generate JWT
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes(jwtOptions.Value.Key);

            var claims = new List<Claim>
            {
                new(AppClaims.StaffId, staff.Id.ToString()),
                new(AppClaims.StaffName, staff.StaffName),
                new(AppClaims.StaffNo, staff.StaffNumber),
                new(ClaimTypes.Role, staff.Role.ToString()),
            };

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddHours(12),
                Issuer = jwtOptions.Value.Issuer,
                Audience = jwtOptions.Value.Audience,
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(key),
                    SecurityAlgorithms.HmacSha256Signature
                )
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            var tokenString = tokenHandler.WriteToken(token);

            return new AuthenticationResponseDTO
            {
                AccessToken = tokenString
            };
        }
    }
}
