using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Options;
using SmartCitySurveillance.Models.Incidents;
using SmartCitySurveillance.Models.Options;

namespace SmartCitySurveillance.Core.Services;

public interface IIncidentAttachmentService
{
    /// <summary>
    /// Upload Incident Attachment to the Directory
    /// </summary>
    /// <param name="file"></param>
    /// <param name="incidentId"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    Task<ErrorOr<IncidentAttachmentUploadResponse>> UploadAttachmentAsync(IFormFile file, int incidentId ,CancellationToken cancellationToken = default);

    /// <summary>
    /// Get File Stream of Incident Attachment
    /// </summary>
    /// <param name="attachment"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    Task<ErrorOr<GetIncidentAttachmentFileStreamResponse>> GetAttachmentFileStreamAsync(IncidentAttachment attachment);
}

public class IncidentAttachmentService : IIncidentAttachmentService
{
    private readonly IncidentAttachmentOptions _opt;

    public IncidentAttachmentService(IOptions<IncidentAttachmentOptions> options)
    {
        _opt = options.Value;
    }

    public async Task<ErrorOr<GetIncidentAttachmentFileStreamResponse>> GetAttachmentFileStreamAsync(IncidentAttachment attachment)
    {
        try
        {
            string directoryPath = Path.Combine(_opt.AttachmentBasePath, attachment.IncidentId.ToString());
            var fileName = $"{attachment.AttachmentName}{attachment.AttachmentExtension}";
            var fullPath = Path.Combine(directoryPath, fileName);

            if (!Directory.Exists(directoryPath))
                return ScopeErrors.AttachmentNotFound;

            if (!File.Exists(fullPath))
                return ScopeErrors.AttachmentNotFound;

            var stream = new FileStream(
                path: fullPath,
                mode: FileMode.Open,
                access: FileAccess.Read,
                share: FileShare.Read,
                bufferSize: 64 * 1024,
                options: FileOptions.Asynchronous | FileOptions.SequentialScan
            );

            var provider = new FileExtensionContentTypeProvider();
            var contentType = string.Empty;
            if (fullPath is not null) provider.TryGetContentType(fullPath, out contentType);

            if (string.IsNullOrEmpty(contentType))
            {
                contentType = "application/octet-stream";
            }

            var response = new GetIncidentAttachmentFileStreamResponse() { FileStream = stream, ContentType = contentType };

            return await Task.FromResult(response);
        }
        catch (Exception ex)
        {
            return ScopeErrors.FailedToGetFile(ex.Message);
        }
    }

    public async Task<ErrorOr<IncidentAttachmentUploadResponse>> UploadAttachmentAsync(IFormFile file, int incidentId, CancellationToken cancellationToken = default)
    {
        try
        {
            if (file is null || file.Length == 0)
            {
                return ScopeErrors.FileIsRequired;
            }

            var mimeOk = file.ContentType?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) == true
                      || file.ContentType?.StartsWith("video/", StringComparison.OrdinalIgnoreCase) == true;

            var ext = Path.GetExtension(file.FileName);
            var allowed = new HashSet<string>(_opt.AllowedExtensions, StringComparer.OrdinalIgnoreCase);

            if (!mimeOk || !allowed.Contains(ext))
            {
                return ScopeErrors.InvalidFileType;
            }

            if (_opt.MaxSizeBytes > 0 && file.Length > _opt.MaxSizeBytes)
            {
                return ScopeErrors.InvalidFileSize(_opt.MaxSizeBytes);
            }

            string directoryPath = Path.Combine(_opt.AttachmentBasePath, incidentId.ToString());
            Directory.CreateDirectory(directoryPath);

            var baseName = Path.GetFileNameWithoutExtension(file.FileName);
            foreach (var c in Path.GetInvalidFileNameChars()) baseName = baseName.Replace(c, '_');
            if (string.IsNullOrWhiteSpace(baseName)) baseName = "incident_attachment";

            var fileName = $"{baseName}_{Guid.NewGuid():N}";
            var finalName = $"{fileName}{ext}";
            var fullPath = Path.Combine(directoryPath, finalName);

            await using var fs = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
            await using var src = file.OpenReadStream();
            await src.CopyToAsync(fs, cancellationToken);

            return new IncidentAttachmentUploadResponse() { AttachmentExtension = ext, AttachmentName = fileName };
        }
        catch (Exception ex) {
            return ScopeErrors.FailedToUploadFile(ex.Message);
        }
    }

    public class ScopeErrors
    {
        public static Error FailedToUploadFile(string? errorMessage = null) => Error.Conflict(ScopeErrorCodes.FailedToUploadFile, !string.IsNullOrEmpty(errorMessage) ? errorMessage : "Failed to upload attachment!");
        public static Error FailedToGetFile(string? errorMessage = null) => Error.Conflict(ScopeErrorCodes.FailedToGetFile, !string.IsNullOrEmpty(errorMessage) ? errorMessage : "Failed to get attachment!");
        public static readonly Error InvalidFileType = Error.Conflict(ScopeErrorCodes.InvalidFileType, "Invalid file type!");
        public static readonly Error FileIsRequired = Error.Conflict(ScopeErrorCodes.FileIsRequired, "No file is provided!");
        public static Error InvalidFileSize(long maxFileSize) => Error.Conflict(ScopeErrorCodes.InvalidFileSize, $"File too large. Limit: {maxFileSize} bytes.");
        public static readonly Error AttachmentNotFound = Error.NotFound(ScopeErrorCodes.AttachmentNotFound, "Attachment Not Found!");
        public static readonly Error DirectoryNotFound = Error.NotFound(ScopeErrorCodes.DirectoryNotFound, "Directory Not Found!");
    }

    public class ScopeErrorCodes
    {
        public const string FailedToUploadFile = "[[FAILED_TO_UPLOAD_FILE]]";
        public const string FailedToGetFile = "[[FAILED_TO_GET_FILE]]";
        public const string InvalidFileType = "[[INVALID_FILE_TYPE]]";
        public const string InvalidFileSize = "[[INVALID_FILE_SIZE]]";
        public const string FileIsRequired = "[[FILE_NOT_FOUND]]";
        public const string AttachmentNotFound = "[[ATTACHMENT_NOT_FOUND]]";
        public const string DirectoryNotFound = "[[DIRECTORY_NOT_FOUND]]";
    }
}
