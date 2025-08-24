
namespace SmartCitySurveillance.Domain;

public class Camera
{
    /// <summary>
    /// Camera Identifier
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Camera Name
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Facility that the Camera Monitor
    /// </summary>
    public int FacilityId { get; set; }

    /// <summary>
    /// Navigation Properties to the Facility (FK: FacilityId)
    /// </summary>
    public virtual Facility Facility { get; set; }
}

public class CameraDomainConfigurations : IEntityTypeConfiguration<Camera>
{
    public void Configure(EntityTypeBuilder<Camera> builder)
    {
        builder.HasKey(c => c.Id);

        builder.HasIndex(c => c.FacilityId);
        builder.HasIndex(c => c.Name);

        builder.Property(c => c.Name).IsRequired();
        builder.Property(c => c.FacilityId).IsRequired();

        builder.HasOne(c => c.Facility)
          .WithMany(f => f.Cameras)
          .HasForeignKey(c => c.FacilityId);
    }
}
