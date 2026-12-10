using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using SchoolAccount.SharedKernel;
using SchoolAccount.Web.Mvc.Authentication.Models;
using static SchoolAccount.Web.Mvc.Authentication.ClaimConstants;

namespace SchoolAccount.Web.Mvc.Authentication.Extensions;

public static class ServiceCollectionExtensions
{
    public static void AddDsiAuthentication(
        this IServiceCollection services,
        IConfigurationManager configuration
    )
    {
        services
            .AddOptions<AuthenticationSettings>()
            .Bind(configuration.GetRequiredSection(AuthenticationSettings.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpContextAccessor();

        services
            .AddAuthentication(options =>
            {
                options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            })
            .AddCookie(options => options.AccessDeniedPath = "/error/403")
            .AddOpenIdConnect(DsiAuthenticationSchemes.CodeFlow, _ => { })
            .AddOpenIdConnect(DsiAuthenticationSchemes.IdTokenFlow, _ => { });

        services
            .AddOptions<OpenIdConnectOptions>(DsiAuthenticationSchemes.CodeFlow)
            .Configure<IOptions<AuthenticationSettings>>(
                (options, settings) =>
                {
                    ConfigureSharedOptions(options, settings.Value);

                    options.ClientId = settings.Value.ClientId;
                    options.ClientSecret = settings.Value.ClientSecret;
                    options.ResponseType = OpenIdConnectResponseType.Code;
                }
            );

        services
            .AddOptions<OpenIdConnectOptions>(DsiAuthenticationSchemes.IdTokenFlow)
            .Configure<IOptions<AuthenticationSettings>>(
                (options, settings) =>
                {
                    ConfigureSharedOptions(options, settings.Value);

                    options.ClientId = settings.Value.LegacyClientId;
                    options.ResponseType = OpenIdConnectResponseType.IdToken;
                }
            );

        services.AddScoped<IUserContext, UserContext>();
    }

    private static void ConfigureSharedOptions(
        OpenIdConnectOptions options,
        AuthenticationSettings settings
    )
    {
        options.Authority = settings.Authority;
        options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.SkipUnrecognizedRequests = true;

        options.Scope.Add(Organisation);
        options.Scope.Add(Email);
        options.SaveTokens = true;
        options.GetClaimsFromUserInfoEndpoint = true;

        options.MapInboundClaims = false;

        options.Events.OnSignedOutCallbackRedirect = RedirectToStartWhenStateIsUnreadable;
    }

    /// <summary>
    /// The handler only redirects from the signed-out callback if it can read the state. Both
    /// schemes share the callback path and the first registered one handles it, so a sign-out
    /// started by the other scheme (or one returned without state) would end on an empty page.
    /// </summary>
    private static Task RedirectToStartWhenStateIsUnreadable(RemoteSignOutContext context)
    {
        if (string.IsNullOrEmpty(context.Properties?.RedirectUri))
        {
            context.Response.Redirect("/");
            context.HandleResponse();
        }

        return Task.CompletedTask;
    }
}
