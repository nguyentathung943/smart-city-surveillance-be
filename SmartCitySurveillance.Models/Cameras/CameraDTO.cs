namespace SmartCitySurveillance.Models.Cameras;

public class CameraDTO
{
    /// <summary>
    /// Camera Identifier
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Camera Name
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Facility that the Camera in charge
    /// </summary>
    public int FacilityId { get; set; }
}
