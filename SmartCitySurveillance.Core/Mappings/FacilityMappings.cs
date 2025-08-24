
using SmartCitySurveillance.Models.Facilities;

namespace SmartCitySurveillance.Core.Mappings;

public static class FacilityMappings
{
    public static FacilityDTO ToFacilityDTO(this Facility facility)
    {
        return new()
        {
            Id = facility.Id,
            Name = facility.Name,
            Address = facility.Address,
            Cameras = facility.Cameras.Select(x => x.ToCameraDTO()).ToList()
        };
    }
}
