
using SmartCitySurveillance.Models.Staff;

namespace SmartCitySurveillance.Core.Mappings;

public static class StaffMappings
{
    public static StaffDTO ToFacilityDTO(this Staff staff)
    {
        return new()
        {
            Id = staff.Id,
            StaffNumber = staff.StaffNumber,
            StaffName = staff.StaffName,
            Role = staff.Role
        };
    }
}
