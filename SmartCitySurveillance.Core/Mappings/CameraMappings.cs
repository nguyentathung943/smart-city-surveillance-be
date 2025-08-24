using SmartCitySurveillance.Models.Cameras;

namespace SmartCitySurveillance.Core.Mappings;

public static class CameraMappings
{
    public static CameraDTO ToCameraDTO(this Camera camera)
    {
        return new()
        {
            FacilityId = camera.FacilityId,
            Id = camera.Id,
            Name = camera.Name
        };
    } 
}
