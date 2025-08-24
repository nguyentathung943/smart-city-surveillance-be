
namespace SmartCitySurveillance.Domain;

public class Facility
{
    /// <summary>
    /// Identifier
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Facility Name
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Facility Address
    /// </summary>
    public string Address { get; set; }

    /// <summary>
    /// Navigation Properties for Facility Cameras
    /// </summary>
    public ICollection<Camera> Cameras { get; set; }
}

public class FacilityDomainConfigurations : IEntityTypeConfiguration<Facility>
{
    public void Configure(EntityTypeBuilder<Facility> builder)
    {
        builder.HasKey(f => f.Id);

        builder.HasIndex(f => f.Name);

        builder.Property(f => f.Name).IsRequired();
        builder.Property(f => f.Address).IsRequired();
    }
}
