using Microsoft.EntityFrameworkCore;
using SmartCitySurveillance.Models.Cameras;
using SmartCitySurveillance.Models.Facilities;
using SmartCitySurveillance.Models.Incidents;
using SmartCitySurveillance.Shared;
using System.Net.Mail;

namespace SmartCitySurveillance.UnitTests.Helpers;

/// <summary>
/// Provides reusable seed objects for unit tests.
/// </summary>
public static class DataSeedHelper
{
    #region Camera
    static Camera Camera1 => new Camera { Id = 301, Name = "A", FacilityId = Facility1.Id };
    static Camera Camera2 => new Camera { Id = 302, Name = "B", FacilityId = Facility2.Id };
    static Camera Camera3 => new Camera { Id = 303, Name = "C", FacilityId = Facility1.Id };
    static Camera Camera4 => new Camera { Id = 304, Name = "D", FacilityId = Facility2.Id };
    static List<Camera> AllCameras => new List<Camera>() { Camera1, Camera2, Camera3, Camera4 };

    public static List<CameraDTO> GetCameraDTOs()
    {
        return AllCameras.Select(c => c.ToCameraDTO()).ToList();
    }

    public static List<Camera> SeedCameras(ApplicationDBContext db)
    {
        SeedFacilities(db);
        db.Cameras.AddRange(AllCameras);
        db.SaveChanges();

        return AllCameras;
    }
    #endregion

    #region Staff
    public static Staff Operator => new Staff
    {
        Id = 201,
        StaffNumber = "OP201",
        StaffName = "Operator 001",
        Role = UserRole.Operator,
        EmailAdress = "ops201@test.local"
    };

    public static Staff GuardWithEmail => new Staff
    {
        Id = 202,
        StaffNumber = "SG202",
        StaffName = "Guard 202",
        Role = UserRole.SecurityGuard,
        EmailAdress = "guard202@test.local"
    };

    public static Staff GuardWithoutEmail => new Staff
    {
        Id = 203,
        StaffNumber = "SG203",
        StaffName = "Guard 203",
        Role = UserRole.SecurityGuard,
        EmailAdress = string.Empty
    };

    public static Staff GuardWithoutCamera => new Staff
    {
        Id = 204,
        StaffNumber = "SG204",
        StaffName = "Guard 204",
        Role = UserRole.SecurityGuard,
        EmailAdress = "guard204@test.local"
    };

    public static List<Staff> AllStaffs => new List<Staff>() { Operator, GuardWithEmail, GuardWithoutEmail, GuardWithoutCamera };

    public static Staff SeedStaff(ApplicationDBContext db, Staff staff)
    {
        db.Staffs.Add(staff);
        db.SaveChanges();

        return staff;
    }
    #endregion

    #region Facility
    static Facility Facility1 => new Facility { Id = 101, Name = "HQ", Address = "HCMC", Cameras = new List<Camera>() { } };
    static Facility Facility2 => new Facility { Id = 102, Name = "Branch", Address = "SG", Cameras = new List<Camera>() { } };
    static List<Facility> AllFacilities => new List<Facility>() { Facility1, Facility2 };

    public static List<FacilityDTO> GetFacilityDTOs()
    {
        return AllFacilities.Select(x => x.ToFacilityDTO()).ToList();
    }

    public static List<Facility> SeedFacilities(ApplicationDBContext db)
    {
        db.Facilities.AddRange(AllFacilities);
        db.SaveChanges();

        return AllFacilities;
    }
    #endregion

    #region OutboxMessage
    static OutboxMessage MessageWithInvalidPayload => new OutboxMessage { EventType = nameof(IncidentEventDTO), Payload = "{ This is indeed an invalid JSON }" };

    public static void SeedIncidentOutBoxMessage(ApplicationDBContext db, OutboxMessage message)
    {
        db.OutboxMessages.Add(message);
        db.SaveChanges();
    }

    public static OutboxMessage SeedIncidentOutBoxMessageWithCorruptedPayload(ApplicationDBContext db)
    {
        db.OutboxMessages.Add(MessageWithInvalidPayload);
        db.SaveChanges();

        return MessageWithInvalidPayload;
    }

    #endregion

    #region Staff Camera
    static StaffCamera GuardWithEmailAndCamera => new StaffCamera { StaffId = GuardWithEmail.Id, CameraId = Camera1.Id };
    static StaffCamera GuardWithoutEmailAndCamera => new StaffCamera { StaffId = GuardWithoutEmail.Id, CameraId = Camera2.Id };

    public static StaffCamera SeedValidGuardWithCamera(ApplicationDBContext db)
    {
        db.Staffs.Add(GuardWithEmail);
        db.Facilities.Add(Facility1);
        db.Cameras.Add(Camera1);
        db.StaffCameras.Add(GuardWithEmailAndCamera);
        db.SaveChanges();

        return GuardWithEmailAndCamera;
    }

    public static List<StaffCamera> SeedValidGuardWithCameras(ApplicationDBContext db)
    {
        db.Staffs.Add(GuardWithEmail);
        db.Facilities.Add(Facility1);
        db.Cameras.Add(Camera1);
        db.Cameras.Add(Camera3);

        var staffCamera1 = new StaffCamera { CameraId = Camera1.Id, StaffId = GuardWithEmail.Id };
        var staffCamera3 = new StaffCamera { CameraId = Camera3.Id, StaffId = GuardWithEmail.Id };
        db.StaffCameras.Add(staffCamera1);
        db.StaffCameras.Add(staffCamera3);
        db.SaveChanges();

        return new() { staffCamera1, staffCamera3 };
    }

    public static StaffCamera SeedInvalidGuardWithCamera(ApplicationDBContext db)
    {
        db.Staffs.Add(GuardWithoutEmail);
        db.Facilities.Add(Facility2);
        db.Cameras.Add(Camera2);
        db.StaffCameras.Add(GuardWithoutEmailAndCamera);
        db.SaveChanges();

        return GuardWithoutEmailAndCamera;
    }
    #endregion

    #region Incident

    static Incident IncidentFromCamera1 => new Incident { 
        Id = 502,
        CameraId = GuardWithEmailAndCamera.CameraId,
        AssignedGuardStaffId = GuardWithEmailAndCamera.StaffId,
        IncidentTypeName = "Intrusion",
        Instruction = "Go And Check",
        ExternalEventId = $"evt-11223",
        CreatedUtc = DateTime.UtcNow.AddMinutes(-5)
    };

    static Incident IncidentFromCamera2 => new Incident
    {
        Id = 503,
        CameraId = GuardWithoutEmailAndCamera.CameraId,
        AssignedGuardStaffId = GuardWithoutEmailAndCamera.StaffId,
        IncidentTypeName = "Stranger",
        Instruction = "Please go and check",
        ExternalEventId = $"evt-445666",
        CreatedUtc = DateTime.UtcNow.AddMinutes(-1)
    };

    static IncidentAttachment Attachment1 => new IncidentAttachment
    {
        Id = 601,
        AttachmentExtension = ".pdf",
        AttachmentName = "Attachment 01",
        IncidentId = IncidentFromCamera1.Id,
        UploadedUtc = DateTime.UtcNow.AddMinutes(-5)
    };

    static IncidentAttachment Attachment2 => new IncidentAttachment
    {
        Id = 602,
        AttachmentExtension = ".pdf",
        AttachmentName = "Attachment 02",
        IncidentId = IncidentFromCamera1.Id,
        UploadedUtc = DateTime.UtcNow.AddMinutes(-1)
    };

    public static Incident SeedValidIncident(ApplicationDBContext db)
    {
        db.Staffs.Add(GuardWithEmail);
        db.Facilities.Add(Facility1);
        db.Cameras.Add(Camera1);
        db.StaffCameras.Add(GuardWithEmailAndCamera);
        db.Incidents.Add(IncidentFromCamera1);
        db.SaveChanges();

        return IncidentFromCamera1;
    }

    public static List<Incident> SeedValidIncidents(ApplicationDBContext db)
    {
        db.Staffs.Add(GuardWithEmail);
        db.Staffs.Add(GuardWithoutEmail);

        db.Facilities.Add(Facility1);
        db.Facilities.Add(Facility2);

        db.Cameras.Add(Camera1);
        db.Cameras.Add(Camera2);

        db.StaffCameras.Add(GuardWithEmailAndCamera);
        db.StaffCameras.Add(GuardWithoutEmailAndCamera);

        db.Incidents.Add(IncidentFromCamera1);
        db.Incidents.Add(IncidentFromCamera2);

        db.SaveChanges();

        return new List<Incident>() { IncidentFromCamera1, IncidentFromCamera2 };
    }

    public static IncidentAttachment SeedValidIncidentAttachment(ApplicationDBContext db)
    {
        var incident = SeedValidIncident(db);
        db.IncidentAttachments.Add(Attachment1);
        db.SaveChanges();

        var attachment = db.IncidentAttachments.FirstOrDefault();

        return attachment ?? Attachment1;
    }

    public static List<IncidentAttachment> SeedValidIncidentAttachments(ApplicationDBContext db)
    {
        var incident = SeedValidIncident(db);
        db.IncidentAttachments.Add(Attachment1);
        db.IncidentAttachments.Add(Attachment2);
        db.SaveChanges();
        return new List<IncidentAttachment>() { Attachment1, Attachment2 }.OrderBy(x => x.UploadedUtc).ToList();
    }
    #endregion
}
