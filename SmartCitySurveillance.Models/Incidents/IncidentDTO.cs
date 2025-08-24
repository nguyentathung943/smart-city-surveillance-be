
namespace SmartCitySurveillance.Models.Incidents;

public class IncidentDTO
{
    /// <summary>
    /// Identifier
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Camera Identifier
    /// </summary>
    public int CameraId { get; set; }

    /// <summary>
    /// Camera Name
    /// </summary>
    public string CameraName { get; set; } = string.Empty;

    /// <summary>
    /// Name of Incident Type
    /// </summary>
    public string IncidentTypeName { get; set; } = string.Empty;

    /// <summary>
    /// Instruction Description
    /// </summary>
    public string Instruction { get; set; } = string.Empty;

    /// <summary>
    /// Guard Staff to be dispatched
    /// </summary>
    public int? AssignedGuardStaffId { get; set; } = null;
    
    /// <summary>
    /// Assign Staff Name
    /// </summary>
    public string AssignedStaffName { get; set; } = string.Empty;

    /// <summary>
    /// Created At Datetime
    /// </summary>
    public DateTime CreatedUtc { get; set; }
}
