
using System.ComponentModel.DataAnnotations;

namespace SmartCitySurveillance.Models.Options;

public class OutboxIncidentJobOptions
{
    public const string ConfigurationSection = nameof(OutboxIncidentJobOptions);

    [Required(ErrorMessage = "Interval is required!")]
    public TimeSpan Interval { get; set; }

    [Required(ErrorMessage = "BatchSize is required!")]
    public int BatchSize { get; set; }

    [Required(ErrorMessage = "IncidentUrlBase is required!")]
    public string IncidentUrlBase { get; set; }
}
