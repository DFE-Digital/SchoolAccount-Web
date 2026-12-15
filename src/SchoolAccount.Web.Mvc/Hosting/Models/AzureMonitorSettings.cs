namespace SchoolAccount.Web.Mvc.Hosting.Models;

public static class AzureMonitorSettings
{
    /// <summary>
    /// Azure Monitor's connection string variable, set from App Configuration when deployed.
    /// </summary>
    public const string ConnectionStringEnvironmentVariable =
        "APPLICATIONINSIGHTS_CONNECTION_STRING";

    /// <summary>
    /// The browser Application Insights instance's connection string variable, kept apart from
    /// the server one so user behaviour analytics go to their own instance.
    /// </summary>
    public const string BrowserConnectionStringEnvironmentVariable =
        "APPLICATIONINSIGHTS_CONNECTION_STRING_BROWSER";

    /// <summary>
    /// True when the connection string environment variable has a value.
    /// </summary>
    public static bool IsConfigured(IConfiguration configuration) =>
        !string.IsNullOrWhiteSpace(configuration[ConnectionStringEnvironmentVariable]);
}
