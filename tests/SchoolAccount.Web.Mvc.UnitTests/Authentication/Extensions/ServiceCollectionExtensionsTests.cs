using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using SchoolAccount.TestCommon.Constants;
using SchoolAccount.Web.Mvc.Authentication;
using SchoolAccount.Web.Mvc.Authentication.Extensions;
using SchoolAccount.Web.Mvc.Authentication.Models;
using Shouldly;

namespace SchoolAccount.Web.Mvc.UnitTests.Authentication.Extensions;

public class ServiceCollectionExtensionsTests
{
    [Fact]
    public void Configures_the_code_flow_scheme_with_the_v2_client()
    {
        // Arrange
        var services = new ServiceCollection();

        using var configuration = BuildConfiguration();
        services.AddDsiAuthentication(configuration);

        // Act
        var oidc = GetOidcOptions(services, DsiAuthenticationSchemes.CodeFlow);

        // Assert
        oidc.ShouldSatisfyAllConditions(
            claim => claim.ClientId.ShouldBe("test-client-id"),
            claim => claim.ClientSecret.ShouldBe("test-client-secret"),
            claim => claim.ResponseType.ShouldBe(OpenIdConnectResponseType.Code)
        );
    }

    [Fact]
    public void Configures_the_id_token_flow_scheme_with_the_legacy_client()
    {
        // Arrange
        var services = new ServiceCollection();

        using var configuration = BuildConfiguration();
        services.AddDsiAuthentication(configuration);

        // Act
        var oidc = GetOidcOptions(services, DsiAuthenticationSchemes.IdTokenFlow);

        // Assert
        oidc.ShouldSatisfyAllConditions(
            claim => claim.ClientId.ShouldBe("test-legacy-client-id"),
            claim => claim.ClientSecret.ShouldBeNull(),
            claim => claim.ResponseType.ShouldBe(OpenIdConnectResponseType.IdToken)
        );
    }

    [Theory]
    [InlineData(DsiAuthenticationSchemes.CodeFlow)]
    [InlineData(DsiAuthenticationSchemes.IdTokenFlow)]
    public void Configures_the_options_both_schemes_share(string scheme)
    {
        // Arrange
        var services = new ServiceCollection();

        using var configuration = BuildConfiguration();
        services.AddDsiAuthentication(configuration);

        // Act
        var oidc = GetOidcOptions(services, scheme);

        // Assert
        oidc.ShouldSatisfyAllConditions(
            claim => claim.Authority.ShouldBe(UrlConstants.OidcAuthorityUrl),
            claim => claim.SignInScheme.ShouldBe(CookieAuthenticationDefaults.AuthenticationScheme),
            claim => claim.CallbackPath.Value.ShouldBe(UrlConstants.OidcSignInUrl),
            claim => claim.SkipUnrecognizedRequests.ShouldBeTrue(),
            claim => claim.Scope.ShouldContain("organisation"),
            claim => claim.Scope.ShouldContain("email"),
            claim => claim.SaveTokens.ShouldBeTrue(),
            claim => claim.GetClaimsFromUserInfoEndpoint.ShouldBeTrue(),
            claim => claim.MapInboundClaims.ShouldBeFalse()
        );
    }

    [Theory]
    [InlineData("Authority")]
    [InlineData("ClientId")]
    [InlineData("ClientSecret")]
    [InlineData("LegacyClientId")]
    public void Fails_validation_when_a_setting_is_empty(string setting)
    {
        // Arrange
        var services = new ServiceCollection();

        using var configuration = BuildConfiguration();
        configuration[$"{AuthenticationSettings.SectionName}:{setting}"] = "";
        services.AddDsiAuthentication(configuration);

        var provider = services.BuildServiceProvider();

        // Act
        var exception = Should.Throw<OptionsValidationException>(() =>
            provider.GetRequiredService<IOptions<AuthenticationSettings>>().Value
        );

        // Assert
        exception.Message.ShouldContain(setting);
    }

    private static OpenIdConnectOptions GetOidcOptions(ServiceCollection services, string scheme)
    {
        return services
            .BuildServiceProvider()
            .GetRequiredService<IOptionsMonitor<OpenIdConnectOptions>>()
            .Get(scheme);
    }

    private static ConfigurationManager BuildConfiguration()
    {
        var configManager = new ConfigurationManager();
        configManager.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                [$"{AuthenticationSettings.SectionName}:Authority"] = "https://idp.example.com",
                [$"{AuthenticationSettings.SectionName}:ClientId"] = "test-client-id",
                [$"{AuthenticationSettings.SectionName}:ClientSecret"] = "test-client-secret",
                [$"{AuthenticationSettings.SectionName}:LegacyClientId"] = "test-legacy-client-id",
                [$"{AuthenticationSettings.SectionName}:MetadataAddress"] =
                    "https://idp.example.com/.well-known/openid-configuration",
            }
        );

        return configManager;
    }
}
