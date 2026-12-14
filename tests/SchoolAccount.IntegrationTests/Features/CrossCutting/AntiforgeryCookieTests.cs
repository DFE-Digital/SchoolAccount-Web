using Microsoft.AspNetCore.Antiforgery;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Net.Http.Headers;
using NSubstitute;
using SchoolAccount.Application.Features.Collect.GetCensusJourney;
using SchoolAccount.IntegrationTests.Common;
using SchoolAccount.IntegrationTests.Common.Extensions;
using SchoolAccount.IntegrationTests.Common.Stubs;
using Shouldly;
using static SchoolAccount.IntegrationTests.Common.Builders.Features.Collect.GetCensusJourney.Responses.GetCensusJourneyResponseBuilder;
using static SchoolAccount.TestCommon.Constants.UrlConstants;
using static Xunit.TestContext;
using SameSiteMode = Microsoft.Net.Http.Headers.SameSiteMode;

namespace SchoolAccount.IntegrationTests.Features.CrossCutting;

// A Strict cookie is left off when the browser arrives from DfE Sign-in, so the app issues a new
// one and sign-out forms already open in other windows fail antiforgery validation
public class AntiforgeryCookieTests : IClassFixture<SchoolAccountWebApplicationFactory<Program>>
{
    private const string _cookieNamePrefix = ".AspNetCore.Antiforgery.";

    private readonly HttpClient _client;

    public AntiforgeryCookieTests(SchoolAccountWebApplicationFactory<Program> factory)
    {
        var getCensusJourneyHandler = Stub.CensusJourneyHandler();
        getCensusJourneyHandler
            .Handle(Arg.Any<GetCensusJourneyQuery>(), Arg.Any<CancellationToken>())
            .Returns(AGetCensusJourneyResponse().AsSuccess());

        _client = factory.CreateAuthorisedClient(services =>
        {
            services.StubQueryHandler(getCensusJourneyHandler);

            // The factory disables antiforgery, so put the real one back to issue the cookie
            services.RemoveAll<IAntiforgery>();
            services.AddAntiforgery();
        });
    }

    [Fact]
    public async Task The_antiforgery_cookie_is_sent_on_navigations_from_other_sites()
    {
        // Arrange & Act
        var response = await _client.GetAsync(JourneyUrl, Current.CancellationToken);

        // Assert
        var antiforgeryCookie = GetAntiforgeryCookie(response);
        antiforgeryCookie.ShouldNotBeNull();
        antiforgeryCookie.SameSite.ShouldBe(SameSiteMode.Lax);
    }

    private static SetCookieHeaderValue? GetAntiforgeryCookie(HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues(HeaderNames.SetCookie, out var setCookieValues))
        {
            return null;
        }

        return SetCookieHeaderValue
            .ParseList([.. setCookieValues])
            .SingleOrDefault(cookie =>
                cookie.Name.StartsWith(_cookieNamePrefix, StringComparison.Ordinal)
            );
    }
}
