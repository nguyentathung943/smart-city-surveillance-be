
using System.ComponentModel.DataAnnotations;

namespace SmartCitySurveillance.Models.Options;

public class CameraStreamOptions
{
    public const string ConfigurationSection = nameof(CameraStreamOptions);

    [Required(ErrorMessage = "BaseStreamPath is required!")]
    public string BaseStreamPath { get; set; }
}
