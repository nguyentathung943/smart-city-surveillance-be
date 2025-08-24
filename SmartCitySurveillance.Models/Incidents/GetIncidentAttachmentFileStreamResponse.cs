
namespace SmartCitySurveillance.Models.Incidents;

public class GetIncidentAttachmentFileStreamResponse
{
    /// <summary>
    /// File Stream
    /// </summary>
    public Stream FileStream { get; set; } = default!;

    /// <summary>
    /// Attachment Content Type
    /// </summary>
    public string ContentType { get; set; } = string.Empty;
}
