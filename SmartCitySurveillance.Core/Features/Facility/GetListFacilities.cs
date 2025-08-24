using SmartCitySurveillance.Models.Facilities;

namespace SmartCitySurveillance.Core.Features.Facility;

/// <summary>
/// Get List Facilities for Ops Staff
/// </summary>
public class GetListFacilities
{
    public class Endpoint : IEndpoint
    {
        public Task ConfigureEndpoint(IEndpointRouteBuilder app)
        {
            var group = app.FacilityGroup();

            group.MapGet("GetList", GetListFacilitiesAsync)
                .WithSummary("Get List Facilities for Ops Staff")
                .RequireAuthorization(p => p.RequireRole(nameof(UserRole.Operator)));

            return Task.CompletedTask;
        }

        public async Task<IResult> GetListFacilitiesAsync(ISender sender)
        {
            var response = await sender.Send(new Request());

            var problemDetails = new ProblemDetails
            {
                Title = "Bad Request",
                Status = StatusCodes.Status400BadRequest,
                Detail = response.FirstError.Description
            };

            return response.IsError ? Results.BadRequest(problemDetails) : Results.Ok(response.Value);
        }
    }

    public class Request: IRequest<ErrorOr<IEnumerable<FacilityDTO>>> { };

    public sealed class Handler(ApplicationDBContext dbContext) : IRequestHandler<Request, ErrorOr<IEnumerable<FacilityDTO>>>
    {
        public async Task<ErrorOr<IEnumerable<FacilityDTO>>> Handle(Request request, CancellationToken cancellationToken)
        {
            var facilities = await dbContext
                .Facilities
                .Include(f => f.Cameras)
                .AsNoTracking()
                .OrderBy(f => f.Name)
                .Select(x => x.ToFacilityDTO())
                .ToListAsync();

            return facilities;
        }
    }
}
