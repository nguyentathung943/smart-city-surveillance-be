
using System.ComponentModel.DataAnnotations;

namespace SmartCitySurveillance.Models.Authentication;

public class AuthenticationRequestDTO
{
    /// <summary>
    /// Staff Number as credential
    /// </summary>
    [Required(ErrorMessage = "Staff Number is required!")]
    [MaxLength(16)]
    public string StaffNumber { get; set; }
}
