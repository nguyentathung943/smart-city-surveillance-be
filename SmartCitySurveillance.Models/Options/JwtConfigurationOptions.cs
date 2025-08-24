using System.ComponentModel.DataAnnotations;

namespace SmartCitySurveillance.Models.Options;

public class JwtConfigurationOptions
{
    public const string ConfigurationSection = nameof(JwtConfigurationOptions);

    [Required(ErrorMessage = "JWT Key is required!")]
    public string Key { get; set; }

    [Required(ErrorMessage = "JWT Issuer is required!")]
    public string Issuer { get; set; }

    [Required(ErrorMessage = "JWT Audience is required!")]
    public string Audience { get; set; }
}
