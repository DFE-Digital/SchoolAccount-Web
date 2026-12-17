using Microsoft.AspNetCore.HttpOverrides;
using SchoolAccount.Web.Mvc.Hosting.Models;
using static SchoolAccount.Web.Mvc.Hosting.Models.ForwardedHeadersSettings;

namespace SchoolAccount.Web.Mvc.Hosting.Extensions;

public static class WebApplicationExtensions
{
    /// <summary>
    /// Trusts the reverse proxy's X-Forwarded-For/X-Forwarded-Proto headers, so the app sees
    /// the original scheme and client IP rather than the proxy's internal HTTP hop. Which
    /// proxies are trusted is scoped per environment by <see cref="ForwardedHeadersSettings"/>.
    /// </summary>
    public static void UseConfiguredForwardedHeaders(
        this WebApplication app,
        IConfiguration configuration
    )
    {
        var section = configuration.GetSection(SectionName);
        var settings = section.Get<ForwardedHeadersSettings>() ?? new ForwardedHeadersSettings();

        var options = new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
        };

        if (settings.TrustAllNetworks)
        {
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        }
        else
        {
            foreach (var network in settings.TrustedNetworks)
            {
                options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
            }
        }

        app.UseForwardedHeaders(options);
    }
}
