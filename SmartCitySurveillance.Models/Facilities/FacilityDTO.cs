using SmartCitySurveillance.Models.Cameras;

namespace SmartCitySurveillance.Models.Facilities;

public class FacilityDTO
{
    /// <summary>
    /// Identifier
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Facility Name
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Facility Address
    /// </summary>
    public string Address { get; set; }

    /// <summary>
    /// Navigation Properties for Facility Cameras
    /// </summary>
    public List<CameraDTO> Cameras { get; set; } = new();
}
