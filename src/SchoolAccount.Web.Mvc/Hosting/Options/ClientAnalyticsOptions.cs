namespace SchoolAccount.Web.Mvc.Hosting.Options;

public sealed class ClientAnalyticsOptions
{
    public bool Enabled { get; set; }

    public string? ConnectionString { get; set; }

    public bool IsConfigured => Enabled && !string.IsNullOrWhiteSpace(ConnectionString);
}
