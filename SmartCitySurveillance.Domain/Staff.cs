
namespace SmartCitySurveillance.Domain;

public class Staff
{
    /// <summary>
    /// User Identifier
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Staff Number (Unique)
    /// </summary>
    public string StaffNumber { get; set; }

    /// <summary>
    /// Staff Name
    /// </summary>
    public string StaffName { get; set; }

    /// <summary>
    /// Staff Email Address
    /// </summary>
    public string EmailAdress { get; set; }

    /// <summary>
    /// Staff Role
    /// </summary>
    public UserRole Role { get; set; }
}

public class StaffDomainConfigurations : IEntityTypeConfiguration<Staff>
{
    public void Configure(EntityTypeBuilder<Staff> builder)
    {
        builder.HasKey(s => s.Id);

        builder.HasIndex(s => s.StaffNumber).IsUnique();
        builder.HasIndex(s => s.Role);

        builder.Property(s => s.StaffNumber).IsRequired();
        builder.Property(s => s.StaffName).IsRequired();

        builder.Property(s => s.Role)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(32);
    }
}
