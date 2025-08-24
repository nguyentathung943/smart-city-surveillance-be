
namespace SmartCitySurveillance.Domain;

public class StaffCamera
{
    public int StaffId { get; set; }
    public Staff Staff { get; set; } = default!;

    public int CameraId { get; set; }
    public Camera Camera { get; set; } = default!;
}

public class StaffCameraConfigurations : IEntityTypeConfiguration<StaffCamera>
{
    public void Configure(EntityTypeBuilder<StaffCamera> b)
    {
        b.HasKey(x => new { x.StaffId, x.CameraId });

        b.HasOne(x => x.Staff)
            .WithMany()
            .HasForeignKey(x => x.StaffId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(x => x.Camera)
            .WithMany()
            .HasForeignKey(x => x.CameraId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(x => x.StaffId);
        b.HasIndex(x => x.CameraId);
    }
}
