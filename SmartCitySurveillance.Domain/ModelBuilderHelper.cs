
namespace SmartCitySurveillance.Domain;

/// <summary>
/// Helper methods to Seed Data for SCS System
/// </summary>
public static class ModelBuilderHelper
{
    public static void Seed(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Facility>().HasData(
            new Facility { Id = 1, Name = "VCC", Address = "HCMC" },
            new Facility { Id = 2, Name = "SG STE", Address = "SG" }
        );

        modelBuilder.Entity<Staff>().HasData(
            new Staff { 
                Id = 1, StaffNumber = "OP001",
                StaffName = "Operator 001",
                Role = UserRole.Operator,
                EmailAdress = "ops001@ste.com"
            },
            new Staff { 
                Id = 2,
                StaffNumber = "SG001",
                StaffName = "Security Guard 001",
                Role = UserRole.SecurityGuard,
                EmailAdress = "guard001@ste.com"
            },
            new Staff { 
                Id = 3,
                StaffNumber = "SG002",
                StaffName = "Security Guard 002",
                Role = UserRole.SecurityGuard,
                EmailAdress = "guard002@ste.com"
            }
        );

        modelBuilder.Entity<Camera>().HasData(
            // VCC
            new Camera { Id = 1, Name = "VCC Lobby 01", FacilityId = 1 },
            new Camera { Id = 2, Name = "VCC Stair 01", FacilityId = 1 },
            new Camera { Id = 3, Name = "VCC Gate 01", FacilityId = 1 },
            new Camera { Id = 4, Name = "VCC Gate 02", FacilityId = 1 },

            // SG STE
            new Camera { Id = 5, Name = "SG Lobby 01", FacilityId = 2 },
            new Camera { Id = 6, Name = "SG Stair 01", FacilityId = 2 },
            new Camera { Id = 7, Name = "SG Gate 01", FacilityId = 2 },
            new Camera { Id = 8, Name = "SG Gate 02", FacilityId = 2 }
        );
        
        // Assign Cameras to Ops Staff
        modelBuilder.Entity<StaffCamera>().HasData(
            // VCC
            new StaffCamera { StaffId = 2, CameraId = 1 },
            new StaffCamera { StaffId = 2, CameraId = 2 },
            new StaffCamera { StaffId = 2, CameraId = 3 },
            new StaffCamera { StaffId = 2, CameraId = 4 },

            // SG STE
            new StaffCamera { StaffId = 3, CameraId = 5 },
            new StaffCamera { StaffId = 3, CameraId = 6 },
            new StaffCamera { StaffId = 3, CameraId = 7 },
            new StaffCamera { StaffId = 3, CameraId = 8 }
        );
    }
}
