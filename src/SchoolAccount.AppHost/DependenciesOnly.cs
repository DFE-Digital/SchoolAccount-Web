using Microsoft.Extensions.Configuration;

namespace SchoolAccount.AppHost;

/// <summary>
/// Lets the AppHost start only the dependencies (SQL Server, the COLLECTPortal Flyway run and
/// Azurite), for when you'd rather run the apps another way.
/// </summary>
internal static class DependenciesOnly
{
    // Set DependenciesOnly=true, for example with `aspire start -- DependenciesOnly=true` or the
    // dependencies-only launch profile. Off by default, so everything starts.
    private const string SettingName = "DependenciesOnly";

    /// <summary>
    /// When DependenciesOnly is set, the resource waits, stopped, until you start it from the
    /// dashboard or with `aspire resource &lt;name&gt; start`. Otherwise it starts as normal.
    /// </summary>
    public static IResourceBuilder<T> WithStartUnlessDependenciesOnly<T>(
        this IResourceBuilder<T> resource
    )
        where T : IResource
    {
        return resource.ApplicationBuilder.Configuration.GetValue(SettingName, defaultValue: false)
            ? resource.WithExplicitStart()
            : resource;
    }
}
