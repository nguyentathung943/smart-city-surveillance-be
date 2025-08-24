
using System.ComponentModel.DataAnnotations;

namespace SmartCitySurveillance.Models.Incidents;

/// <summary>
/// Assumption: Incident Report Request received from Alarm System
/// </summary>
public record IncidentReportRequest
{
    /// <summary>
    /// Camera Identifier
    /// </summary>
    [Required(ErrorMessage = "CameraId is required!")]
    public int CameraId { get; set; }

    /// <summary>
    /// Name of Incident Type
    /// </summary>
    [Required(ErrorMessage = "Incident Type Name is required!")]
    public string IncidentTypeName { get; set; } = string.Empty;

    /// <summary>
    /// Instruction Description
    /// </summary>
    [Required(ErrorMessage = "Incident Type Name is required!")]
    public string Instruction { get; set; } = string.Empty;
}

public class IncidentEventDTO
{
    /// <summary>
    /// Incident Identifier
    /// </summary>
    public string EventId { get; set; }

    /// <summary>
    /// Camera Identifier
    /// </summary>
    public int CameraId { get; set; }

    /// <summary>
    /// Name of Incident Type
    /// </summary>
    public string IncidentTypeName { get; set; }

    /// <summary>
    /// Instruction Description
    /// </summary>
    public string Instruction { get; set; }

    /// <summary>
    /// Date that the Incident Occurred
    /// </summary>
    public DateTimeOffset OccurredAt { get; set; }
}
