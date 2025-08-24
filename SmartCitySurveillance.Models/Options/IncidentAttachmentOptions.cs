
using System.ComponentModel.DataAnnotations;

namespace SmartCitySurveillance.Models.Options;

public class IncidentAttachmentOptions
{
    public const string ConfigurationSection = nameof(IncidentAttachmentOptions);

    [Required(ErrorMessage = "Attachment Base Path is required!")]
    public string AttachmentBasePath { get; set; }

    [Required(ErrorMessage = "MaxSizeBytes is required!")]
    public long MaxSizeBytes { get; set; }

    [Required(ErrorMessage = "AllowedExtensions is required!")]
    public string[] AllowedExtensions { get; set; } = Array.Empty<string>();
}
