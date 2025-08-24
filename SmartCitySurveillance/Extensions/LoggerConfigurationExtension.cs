
using Serilog;

namespace SmartCitySurveillance.Extensions;

public static class LoggerConfigurationExtension
{
    public static void ConfigureApplicationLogging(this WebApplicationBuilder builder)
    {
        Serilog.Debugging.SelfLog.Enable(s => Console.WriteLine($"Internal Error with Serilog {s}"));

        Log.Logger = new LoggerConfiguration()
            .WriteTo.Console()
            .CreateLogger();

        builder.Logging.ClearProviders();
        builder.Services.AddSerilog();
    }
}
