
namespace SmartCitySurveillance.Domain;

public class IncidentAttachment
{
    /// <summary>
    /// Identifier
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Incident (Navigation Properties)
    /// </summary>
    public int IncidentId { get; set; }
    public Incident Incident { get; set; }

    /// <summary>
    /// Attachment Name
    /// </summary>
    public string AttachmentName { get; set; } = string.Empty;

    /// <summary>
    /// Attachment Extension
    /// </summary>
    public string AttachmentExtension { get; set; } = string.Empty;

    /// <summary>
    /// Uploaded At Datetime
    /// </summary>
    public DateTime UploadedUtc { get; set; }
}

public class IncidentAttachmentConfigurations : IEntityTypeConfiguration<IncidentAttachment>
{
    public void Configure(EntityTypeBuilder<IncidentAttachment> builder)
    {
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => x.UploadedUtc);

        builder.HasOne(c => c.Incident)
          .WithMany()
          .HasForeignKey(c => c.IncidentId);
    }
}
