
namespace SmartCitySurveillance.Domain;

public class Incident
{
    /// <summary>
    /// Identifier
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// The unique identifier of the event that process this incident
    /// (comes from the outbox/publisher message).
    /// </summary>
    public string ExternalEventId { get; set; }

    /// <summary>
    /// Camera Identifier
    /// </summary>
    public int CameraId { get; set; }
    public virtual Camera? Camera { get; set; }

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
    public int? AssignedGuardStaffId { get; set; }
    public virtual Staff? GuardStaff { get; set; }

    /// <summary>
    /// Created At Datetime
    /// </summary>
    public DateTime CreatedUtc { get; set; }
}

public class IncidentConfigurations : IEntityTypeConfiguration<Incident>
{
    public void Configure(EntityTypeBuilder<Incident> builder)
    {
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => x.ExternalEventId).IsUnique();
        builder.HasIndex(x => x.AssignedGuardStaffId);

        builder.Property(x => x.AssignedGuardStaffId).IsRequired(false);
        builder.HasOne(c => c.GuardStaff)
          .WithMany()
          .HasForeignKey(c => c.AssignedGuardStaffId);

        builder.HasOne(c => c.Camera)
            .WithMany()
            .HasForeignKey(c => c.CameraId);
    }
}
