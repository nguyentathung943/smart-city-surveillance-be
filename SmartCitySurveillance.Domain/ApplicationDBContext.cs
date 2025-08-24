
namespace SmartCitySurveillance.Domain;

public class ApplicationDBContext: DbContext
{
    private bool? _isSeed { get; set; } = true;

    public DbSet<Staff> Staffs { get; set; }
    public DbSet<Camera> Cameras { get; set; }
    public DbSet<Facility> Facilities { get; set; }
    public DbSet<StaffCamera> StaffCameras { get; set; }
    public DbSet<OutboxMessage> OutboxMessages { get; set; }
    public DbSet<Incident> Incidents { get; set; }
    public DbSet<IncidentAttachment> IncidentAttachments { get; set; }

    public ApplicationDBContext(DbContextOptions<ApplicationDBContext> options, bool? isSeed = true) : base(options)
    {
        _isSeed = isSeed;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(GetType().Assembly);

        if (_isSeed is true)
        {
            modelBuilder.Seed();
        }

        base.OnModelCreating(modelBuilder);
    }
}
