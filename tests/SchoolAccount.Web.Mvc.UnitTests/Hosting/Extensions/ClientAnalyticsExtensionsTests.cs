using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SchoolAccount.Web.Mvc.Hosting.Extensions;
using SchoolAccount.Web.Mvc.Hosting.Models;
using SchoolAccount.Web.Mvc.Hosting.Options;
using Shouldly;

namespace SchoolAccount.Web.Mvc.UnitTests.Hosting.Extensions;

public class ClientAnalyticsExtensionsTests
{
    private const string _browserConnectionString =
        "InstrumentationKey=00000000-0000-0000-0000-000000000000";

    private const string _serverConnectionString =
        "InstrumentationKey=11111111-1111-1111-1111-111111111111";

    [Fact]
    public void Client_analytics_is_configured_from_the_browser_connection_string()
    {
        // Arrange
        var options = BuildOptions(
            new Dictionary<string, string?>
            {
                ["ClientAnalytics:Enabled"] = "true",
                [AzureMonitorSettings.ConnectionStringEnvironmentVariable] =
                    _serverConnectionString,
                [AzureMonitorSettings.BrowserConnectionStringEnvironmentVariable] =
                    _browserConnectionString,
            }
        );

        // Assert
        options.IsConfigured.ShouldBeTrue();
        options.ConnectionString.ShouldBe(_browserConnectionString);
    }

    [Fact]
    public void Client_analytics_is_not_configured_from_the_server_connection_string()
    {
        // Arrange
        var options = BuildOptions(
            new Dictionary<string, string?>
            {
                ["ClientAnalytics:Enabled"] = "true",
                [AzureMonitorSettings.ConnectionStringEnvironmentVariable] =
                    _serverConnectionString,
            }
        );

        // Assert
        options.IsConfigured.ShouldBeFalse();
    }

    private static ClientAnalyticsOptions BuildOptions(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

        var services = new ServiceCollection().AddConfiguredClientAnalytics(configuration);

        using var provider = services.BuildServiceProvider();

        return provider.GetRequiredService<IOptions<ClientAnalyticsOptions>>().Value;
    }
}
