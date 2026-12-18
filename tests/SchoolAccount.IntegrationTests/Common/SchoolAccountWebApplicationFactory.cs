using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using SchoolAccount.IntegrationTests.Common.Fakes;
using SchoolAccount.Web.Mvc.Authentication;

namespace SchoolAccount.IntegrationTests.Common;

public class SchoolAccountWebApplicationFactory<TProgram> : WebApplicationFactory<TProgram>
    where TProgram : class
{
    static SchoolAccountWebApplicationFactory()
    {
        // Each test host watches files, and on Linux every watcher uses up one of a small number of inotify instances
        Environment.SetEnvironmentVariable("DOTNET_USE_POLLING_FILE_WATCHER", "true");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("IntegrationTests");
    }

    public HttpClient CreateAuthorisedClient(
        Action<IServiceCollection>? additionalConfigurableServices = null
    )
    {
        return CreateClient<MockAuthHandler>(additionalConfigurableServices);
    }

    public HttpClient CreateUnauthenticatedClient(
        Action<IServiceCollection>? additionalConfigurableServices = null
    )
    {
        return CreateClient<MockOidcHandler>(additionalConfigurableServices);
    }

    private HttpClient CreateClient<THandler>(
        Action<IServiceCollection>? additionalConfigurableServices = null
    )
        where THandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        const string schemeName = CookieAuthenticationDefaults.AuthenticationScheme;

        return WithWebHostBuilder(builder =>
                builder.ConfigureTestServices(services =>
                {
                    services.RemoveAll<IConfigureOptions<AuthenticationOptions>>();
                    services.RemoveAll<IAuthenticationSchemeProvider>();
                    services.RemoveAll<IConfigureOptions<OpenIdConnectOptions>>();
                    services.RemoveAll<IPostConfigureOptions<OpenIdConnectOptions>>();
                    services.RemoveAll<IConfigureOptions<CookieAuthenticationOptions>>();
                    services.RemoveAll<IConfigureOptions<AuthenticationOptions>>();
                    services.Replace(
                        ServiceDescriptor.Singleton<IAntiforgery, DisabledAntiforgery>()
                    );

                    services
                        .AddAuthentication(authenticationOptions =>
                        {
                            authenticationOptions.DefaultScheme = schemeName;
                            authenticationOptions.DefaultAuthenticateScheme = schemeName;
                            authenticationOptions.DefaultChallengeScheme = schemeName;
                            authenticationOptions.DefaultSignInScheme = schemeName;
                            authenticationOptions.DefaultSignOutScheme = schemeName;
                        })
                        .AddScheme<AuthenticationSchemeOptions, THandler>(schemeName, _ => { })
                        .AddScheme<AuthenticationSchemeOptions, THandler>(
                            DsiAuthenticationSchemes.CodeFlow,
                            _ => { }
                        )
                        .AddScheme<AuthenticationSchemeOptions, THandler>(
                            DsiAuthenticationSchemes.IdTokenFlow,
                            _ => { }
                        );
                    additionalConfigurableServices?.Invoke(services);
                })
            )
            .CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
    }
}
