using SchoolAccount.Web.Mvc.Hosting.Options;

namespace SchoolAccount.Web.Mvc.Hosting.Extensions;

public static class ClientAnalyticsExtensions
{
    public static IServiceCollection AddConfiguredClientAnalytics(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services.Configure<ClientAnalyticsOptions>(options =>
        {
            options.Enabled = configuration.GetValue<bool>("ClientAnalytics:Enabled");

            options.ConnectionString = configuration["APPLICATION_INSIGHTS_CONNECTION_STRING"];
        });

        return services;
    }
}
