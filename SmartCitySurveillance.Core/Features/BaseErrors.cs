
namespace SmartCitySurveillance.Core.Features;

public class Errors
{
    public static Error ValidationError(string errorMessage) => Error.Conflict(ErrorCodes.ValidationError, errorMessage);
    public static Error StaffNotFound => Error.NotFound(ErrorCodes.StaffNotFound, "Staff Not Found!");
    public static Error FacilityNotFound => Error.NotFound(ErrorCodes.FacilityNotFound, "Facility Not Found!");
    public static Error CameraNotFound => Error.NotFound(ErrorCodes.CameraNotFound, "Camera Not Found!");
    public static Error IncidentNotFound => Error.NotFound(ErrorCodes.IncidentNotFound, "Incident Not Found!");
    public static Error CameraNotAuthorized => Error.Forbidden(ErrorCodes.CameraNotAuthorized, "You are not allowed to access this camera!");
    public static Error IncidentNotAuthorized => Error.Forbidden(ErrorCodes.IncidentNotAuthorized, "You are not allowed to view this incident!");
    public static Error AttachmentNotFound => Error.Forbidden(ErrorCodes.AttachmentNotFound, "Attachment Not Found!");
    public static Error AttachmentNotAuthorized => Error.Forbidden(ErrorCodes.AttachmentNotAuthorized, "Attachment Not Authorized!");
}

public class ErrorCodes
{
    public const string ValidationError = "[[INVALID_DATA_MODEL]]";
    public const string StaffNotFound = "[[STAFF_NOT_FOUND]]";
    public const string FacilityNotFound = "[[FACILITY_NOT_FOUND]]";
    public const string CameraNotFound = "[[CAMERA_NOT_FOUND]]";
    public const string CameraNotAuthorized = "[[CAMERA_NOT_AUTHORIZED]]";
    public const string IncidentNotFound = "[[INCIDENT_NOT_FOUND]]";
    public const string IncidentNotAuthorized = "[[INCIDENT_NOT_AUTHORIZED]]";
    public const string AttachmentNotFound = "[[ATTACHMENT_NOT_FOUND]]";
    public const string AttachmentNotAuthorized = "[[ATTACHMENT_NOT_AUTHORIZED]]";
}
