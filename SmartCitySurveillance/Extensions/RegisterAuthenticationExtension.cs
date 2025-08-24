using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Security.Claims;
using SmartCitySurveillance.Models.Options;
using SmartCitySurveillance.Shared;

namespace SmartCitySurveillance.Extensions;

public static class RegisterAuthenticationExtension
{
    public static void ConfigureApplicationAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<JwtConfigurationOptions>()
            .BindConfiguration(JwtConfigurationOptions.ConfigurationSection)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddAuthentication("Bearer")
        .AddJwtBearer(o =>
        {
            var jwt = configuration.GetSection(JwtConfigurationOptions.ConfigurationSection).Get<JwtConfigurationOptions>()!;
            o.TokenValidationParameters = new()
            {
                ValidIssuer = jwt.Issuer,
                ValidAudience = jwt.Audience,
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(jwt.Key)),
                RoleClaimType = ClaimTypes.Role
            };
        });

        services.AddAuthorization(options =>
        {
            options.AddPolicy(AppPolicies.CanViewCameraStream, policy =>
                policy.RequireRole(nameof(UserRole.Operator), nameof(UserRole.SecurityGuard)));
        });

        services.AddHttpContextAccessor();
    }
}
