
using SmartCitySurveillance.Models.Incidents;

namespace SmartCitySurveillance.Core.Mappings;

public static class IncidentMappings
{
    public static IncidentDTO ToIncidentDTO(this Incident incident)
    {
        var returnValue = new IncidentDTO()
        {
            Id = incident.Id,
            CameraId = incident.CameraId,
            CreatedUtc = incident.CreatedUtc.ToLocalTime(),
            AssignedGuardStaffId = incident.AssignedGuardStaffId,
            IncidentTypeName = incident.IncidentTypeName,
            Instruction = incident.Instruction
        };

        if (incident?.GuardStaff is { } guard)
        {
            returnValue.AssignedStaffName = guard.StaffName;
        }

        if (incident?.Camera is { } camera)
        {
            returnValue.CameraName = camera.Name;
        }

        return returnValue;
    }

    public static IncidentAttachmentDTO ToIncidentAttachmentDTO(this IncidentAttachment attachment)
    {
        return new()
        {
            Id = attachment.Id,
            AttachmentName = attachment.AttachmentName,
            AttachmentExtension = attachment.AttachmentExtension,
            IncidentId = attachment.IncidentId,
            UploadedUtc = attachment.UploadedUtc.ToLocalTime()
        };
    }
}
