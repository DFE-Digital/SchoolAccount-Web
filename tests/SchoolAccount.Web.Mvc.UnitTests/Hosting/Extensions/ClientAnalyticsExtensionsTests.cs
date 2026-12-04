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
    [Fact]
    public void Client_analytics_is_configured_from_the_azure_monitor_connection_string()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ClientAnalytics:Enabled"] = "true",
                    [AzureMonitorSettings.ConnectionStringEnvironmentVariable] =
                        "InstrumentationKey=00000000-0000-0000-0000-000000000000",
                }
            )
            .Build();

        var services = new ServiceCollection().AddConfiguredClientAnalytics(configuration);

        // Act
        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<ClientAnalyticsOptions>>().Value;

        // Assert
        options.IsConfigured.ShouldBeTrue();
    }
}
