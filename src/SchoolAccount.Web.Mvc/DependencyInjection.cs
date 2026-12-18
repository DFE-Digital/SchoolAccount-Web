using System.Text.Json;
using GovUk.Frontend.AspNetCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.FeatureManagement;
using SchoolAccount.Web.Mvc.Authentication;
using SchoolAccount.Web.Mvc.Authentication.Extensions;
using SchoolAccount.Web.Mvc.Features.Header;
using SchoolAccount.Web.Mvc.Features.Journey;
using SchoolAccount.Web.Mvc.Hosting.Extensions;
using SchoolAccount.Web.Mvc.Infrastructure;

namespace SchoolAccount.Web.Mvc;

public static class DependencyInjection
{
    public static IServiceCollection AddPresentation(
        this IServiceCollection services,
        IWebHostEnvironment env,
        IConfigurationManager configuration
    )
    {
        services.AddConfiguredDataProtection(configuration);
        services.AddConfiguredOpenTelemetry(configuration, env);
        services.AddConfiguredClientAnalytics(configuration);
        services.AddSession();
        services.AddLaxAntiforgery();
        services.AddDsiAuthentication(configuration);
        services.AddOrganisationClaimPolicy();
        services.AddControllersWithFeatureViews();
        services.AddGovUkFrontend();
        services.AddScoped<IHeaderContentProvider, HeaderContentProvider>();
        services.AddCustomFeatureManagement(configuration);
        services.AddCensusSettings(configuration);

        if (env.IsDevelopment())
        {
            services.AddSassCompiler();
        }

        return services;
    }

    /// <summary>
    /// The antiforgery cookie defaults to SameSite=Strict, so a browser arriving from DfE Sign-in
    /// leaves it off and the app issues a new one. That breaks forms already open in other windows,
    /// such as sign out. Lax keeps the cookie on top-level navigations from other sites but still
    /// leaves it off cross-site form posts, and the forms keep their token check.
    /// </summary>
    private static void AddLaxAntiforgery(this IServiceCollection services)
    {
        services.AddAntiforgery(options => options.Cookie.SameSite = SameSiteMode.Lax);
    }

    private static void AddControllersWithFeatureViews(this IServiceCollection services)
    {
        services
            .AddControllersWithViews(options => options.Conventions.Add(new FeatureConvention()))
            .AddRazorOptions(options =>
            {
                // {0} = view name, {3} = feature folder path (see FeatureViewLocationExpander)
                options.ViewLocationFormats.Insert(0, "/Features/{3}/{0}.cshtml");
                options.ViewLocationFormats.Insert(1, "/Features/Shared/Layout/{0}.cshtml");
                options.ViewLocationFormats.Insert(2, "/Features/Shared/{0}.cshtml");
                options.ViewLocationExpanders.Add(new FeatureViewLocationExpander());
            });
    }

    private static void AddOrganisationClaimPolicy(this IServiceCollection services)
    {
        services
            .AddAuthorizationBuilder()
            .SetDefaultPolicy(
                new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .RequireClaim(ClaimConstants.Organisation)
                    .RequireAssertion(context =>
                    {
                        var claim = context.User.FindFirst(ClaimConstants.Organisation);
                        return claim is not null
                            && !string.IsNullOrWhiteSpace(claim.Value)
                            && HasProperties(claim.Value);
                    })
                    .Build()
            );
    }

    private static bool HasProperties(string obj)
    {
        try
        {
            using var doc = JsonDocument.Parse(obj);
            var root = doc.RootElement;

            return root.ValueKind switch
            {
                JsonValueKind.Object => root.EnumerateObject().Any(),
                JsonValueKind.Array => root.EnumerateArray().Any(),
                JsonValueKind.String => !string.IsNullOrWhiteSpace(root.GetString()),
                JsonValueKind.Null or JsonValueKind.Undefined => false,
                _ => true,
            };
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static void AddCensusSettings(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services
            .AddOptions<CensusSettings>()
            .Bind(configuration.GetSection(CensusSettings.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
    }

    private static void AddCustomFeatureManagement(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services.AddFeatureManagement(configuration);
        services.Configure<ConfigurationFeatureDefinitionProviderOptions>(options =>
            options.CustomConfigurationMergingEnabled = true
        );
    }
}
