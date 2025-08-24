using Amazon.SimpleEmail;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SmartCitySurveillance.Core.Endpoints;
using SmartCitySurveillance.Core.OutboxProcessor;
using SmartCitySurveillance.Core.Services;
using SmartCitySurveillance.Domain;
using SmartCitySurveillance.Models.Options;
using SmartCitySurveillance.Shared;

namespace SmartCitySurveillance.Extensions;

public static class RegisterServicesExtension
{
    public static void ConfigureApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Register Services to Container
        services
            .AddScoped<ICurrentStaffService, CurrentStaffService>()
            .AddScoped<ICameraStreamUrlBuilderService, CameraStreamUrlBuilderService>();

        // MediatR
        services.AddMediatR(config => config.RegisterServicesFromAssemblies(typeof(IEndpoint).Assembly));

        // DB Context
        services.AddDbContext<ApplicationDBContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        // FluentValidator
        services.AddValidatorsFromAssembly(typeof(IEndpoint).Assembly);

        // Camera Stream Options
        services.AddOptions<CameraStreamOptions>()
            .BindConfiguration(CameraStreamOptions.ConfigurationSection)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Outbox Message Processor Options & Outbox Job Processor
        services.AddOptions<OutboxIncidentJobOptions>()
            .BindConfiguration(OutboxIncidentJobOptions.ConfigurationSection)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHostedService<IncidentRequestProcessor>();

        // Register Email Service
        services.AddDefaultAWSOptions(configuration.GetAWSOptions());
        services.AddAWSService<IAmazonSimpleEmailService>();

        var provider = Enum.Parse<EmailProvider>(
            configuration[$"{EmailSettingOptions.ConfigurationSection}:Provider"] ?? "AWS",
            ignoreCase: true);

        if (provider is { })
        {
            services.AddOptions<EmailSettingOptions>()
                .Bind(configuration.GetSection(EmailSettingOptions.GetSectionWithProvider(provider)))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddScoped<IEmailService>(sp =>
            {
                var opts = sp.GetRequiredService<IOptions<EmailSettingOptions>>();
                return provider switch
                {
                    EmailProvider.AWS => ActivatorUtilities.CreateInstance<SESEmailService>(sp, opts),
                    _ => throw new InvalidOperationException($"Unknown provider {provider}")
                };
            });
        }

        // Incident Attachment Options
        services.AddOptions<IncidentAttachmentOptions>()
            .BindConfiguration(IncidentAttachmentOptions.ConfigurationSection)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddScoped<IIncidentAttachmentService, IncidentAttachmentService>();
    }
}
