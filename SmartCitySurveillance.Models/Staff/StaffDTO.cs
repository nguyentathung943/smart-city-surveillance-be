
using SmartCitySurveillance.Shared;

namespace SmartCitySurveillance.Models.Staff;

public class StaffDTO
{
    /// <summary>
    /// User Identifier
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Staff Number (Unique)
    /// </summary>
    public string StaffNumber { get; set; }

    /// <summary>
    /// Staff Name
    /// </summary>
    public string StaffName { get; set; }

    /// <summary>
    /// Staff Role
    /// </summary>
    public UserRole Role { get; set; }
}
