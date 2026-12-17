using Azure.Identity;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using Microsoft.AspNetCore.DataProtection;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using SchoolAccount.Web.Mvc.Hosting.Models;

namespace SchoolAccount.Web.Mvc.Hosting.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Sends traces, metrics and logs to the <see cref="TelemetrySettings.Destination"/>.
    /// </summary>
    /// <remarks>
    /// Throws if the destination isn't configured, except OTLP in development.
    /// </remarks>
    public static IServiceCollection AddConfiguredOpenTelemetry(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment
    )
    {
        var destination = TelemetrySettings.From(configuration).Destination;

        switch (destination)
        {
            case TelemetryDestination.AzureMonitor:
                if (!AzureMonitorSettings.IsConfigured(configuration))
                {
                    throw new InvalidOperationException(
                        $"{TelemetrySettings.SectionName}:{nameof(TelemetrySettings.Destination)} is "
                            + $"{destination}, but {AzureMonitorSettings.ConnectionStringEnvironmentVariable} "
                            + "is not set."
                    );
                }

                // The trace-based log sampler drops every log written during a request. It checks
                // for the Recorded trace flag by equality, and System.Diagnostics.DiagnosticSource 11
                // (which our dependencies pull in) also sets RandomTraceId on request activities.
                // Fixed upstream but only in exporter 1.11.0-beta.1 so far. Remove this once a
                // stable distro has the fix: https://github.com/Azure/azure-sdk-for-net/issues/61704
                services
                    .AddOpenTelemetry()
                    .UseAzureMonitor(options => options.EnableTraceBasedLogsSampler = false);
                break;

            case TelemetryDestination.Otlp:
                if (!OpenTelemetrySettings.IsOtlpConfigured(configuration))
                {
                    if (environment.IsDevelopment())
                    {
                        break;
                    }

                    throw new InvalidOperationException(
                        $"{TelemetrySettings.SectionName}:{nameof(TelemetrySettings.Destination)} is "
                            + $"{destination}, but {OpenTelemetrySettings.OtlpEndpointEnvironmentVariable} "
                            + "is not set."
                    );
                }

                services
                    .AddOpenTelemetry()
                    .UseOtlpExporter()
                    .WithLogging(_ => { }, options => options.IncludeFormattedMessage = true)
                    .WithTracing(tracing =>
                        tracing.AddAspNetCoreInstrumentation().AddHttpClientInstrumentation()
                    )
                    .WithMetrics(metrics =>
                        metrics.AddAspNetCoreInstrumentation().AddHttpClientInstrumentation()
                    );

                // Stops the log exporter logging its own requests, which it would then export,
                // making another request to log. The HttpClient log level override in appsettings
                // also hides these, but this holds even if that level is lowered.
                services.AddHttpClient("OtlpLogExporter").RemoveAllLoggers();
                break;

            case TelemetryDestination.None:
            default:
                break;
        }

        return services;
    }

    /// <summary>
    /// Persists the Data Protection key ring to blob storage, encrypted with a Key Vault key, so
    /// that every instance of the app shares one key ring, and it survives a restart. Without this
    /// the keys are ephemeral and per-instance, which breaks anything encrypted by one instance
    /// and read by another.
    /// </summary>
    /// <remarks>
    /// Falls back to a local key ring when no blob and key are configured, which is
    /// what local development and the integration tests run on.
    /// </remarks>
    public static IServiceCollection AddConfiguredDataProtection(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var settings = configuration
            .GetSection(DataProtectionSettings.SectionName)
            .Get<DataProtectionSettings>()
            ?? new DataProtectionSettings();

        if (!settings.IsConfigured)
        {
            return services;
        }

        var credentials = new DefaultAzureCredential();

        services
            .AddDataProtection()
            .SetApplicationName(DataProtectionSettings.ApplicationName)
            .PersistKeysToAzureBlobStorage(new Uri(settings.KeyRingBlobUri!), credentials)
            .ProtectKeysWithAzureKeyVault(new Uri(settings.KeyEncryptionKeyUri!), credentials);

        return services;
    }
}
