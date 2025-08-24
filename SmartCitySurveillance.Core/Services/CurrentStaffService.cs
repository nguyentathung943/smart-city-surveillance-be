
namespace SmartCitySurveillance.Core.Services;

public interface ICurrentStaffService
{
    int? StaffId { get; }

    bool IsOperatorStaff { get; }
}

public class CurrentStaffService : ICurrentStaffService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentStaffService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public int? StaffId
    {
        get
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user == null || !user.Identity?.IsAuthenticated == true)
                return null;

            var staffIdClaim = user.FindFirst(AppClaims.StaffId)?.Value;
            if (int.TryParse(staffIdClaim, out var id))
                return id;

            return null;
        }
    }

    public bool IsOperatorStaff
    {
        get
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated != true)
                return false;

            return user.IsInRole(UserRole.Operator.ToString());
        }
    }
}
