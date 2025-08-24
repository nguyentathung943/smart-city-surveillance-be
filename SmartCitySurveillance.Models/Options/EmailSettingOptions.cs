

using SmartCitySurveillance.Shared;
using System.ComponentModel.DataAnnotations;

namespace SmartCitySurveillance.Models.Options;

public sealed class EmailSettingOptions
{
    public const string ConfigurationSection = nameof(EmailSettingOptions);

    [Required(ErrorMessage = "SenderEmail is required!")]
    public string SenderEmail { get; set; } = string.Empty;

    public static string GetSectionWithProvider(EmailProvider provider) => $"{ConfigurationSection}:{provider}";
}
