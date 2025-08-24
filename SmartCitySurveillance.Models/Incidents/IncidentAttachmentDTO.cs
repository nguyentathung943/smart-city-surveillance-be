
namespace SmartCitySurveillance.Models.Incidents;

public class IncidentAttachmentDTO
{
    /// <summary>
    /// Identifier
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Incident
    /// </summary>
    public int IncidentId { get; set; }

    /// <summary>
    /// Attachment Name
    /// </summary>
    public string AttachmentName { get; set; } = string.Empty;

    /// <summary>
    /// Attachment Extension
    /// </summary>
    public string AttachmentExtension { get; set; } = string.Empty;

    /// <summary>
    /// Uploaded At Datetime
    /// </summary>
    public DateTime UploadedUtc { get; set; }
}
