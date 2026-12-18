using Azure;
using Azure.Core;
using Azure.Core.Pipeline;
using Azure.Storage.Blobs;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using NSubstitute;
using RichardSzalay.MockHttp;
using SchoolAccount.Infrastructure.Clients.Guidance;
using SchoolAccount.Infrastructure.Config;
using SchoolAccount.SharedKernel;
using Shouldly;
using static System.Net.HttpStatusCode;
using static System.Net.Mime.MediaTypeNames.Application;

namespace SchoolAccount.Infrastructure.UnitTests.Clients.Guidance;

public class BlobStorageGuidanceClientTests : IDisposable
{
    private const string _guidanceUrl =
        "https://guidance.example.com/schoolaccount-guidance-content/SchoolCensus2026_Autumn.json";

    private const string _guidanceContentResponse = """
        {
          "title": "Autumn school census",
          "caption": "Complete your census return",
          "overview": "The school census collects pupil and school data.",
          "importantDates": [
            { "label": "Census day", "date": "2026-10-01" }
          ],
          "understandStatuses": [
            { "Name": "No_Data", "Description": "Nothing has been uploaded to COLLECT yet." }
          ],
          "supportService": {
            "title": "Get help with the Autumn school census",
            "description": "Contact the Autumn school census team (opens in new tab)",
            "url": "https://support.example.com"
          },
          "callToAction": { "Label": "Go to COLLECT", "Url": "https://collect.example.com" },
          "steps": [
            {
              "order": 1,
              "key": "check-census-dates",
              "title": "Check the census dates",
              "body": { "mimeType": "text/html", "content": "<p>There are two important dates to know.</p>" }
            }
          ],
          "links": [
            {
              "title": "Complete the school census",
              "url": "https://guidance.example.com",
              "description": "Guidance on what we need for the school census.",
              "lastUpdated": "2026-10-13"
            }
          ]
        }
        """;

    private readonly CancellationToken _cancellationToken = TestContext.Current.CancellationToken;
    private readonly FakeLogger<BlobStorageGuidanceClient> _logger = new();
    private readonly MockHttpMessageHandler _mockHttp = new();

    public void Dispose()
    {
        _mockHttp.Dispose();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task Guidance_content_is_read_from_the_guidance_json()
    {
        // Arrange
        _mockHttp.When(HttpMethod.Get, _guidanceUrl).Respond(Json, _guidanceContentResponse);
        var client = CreateClient();

        // Act
        var result = await client.GetGuidance(new Uri(_guidanceUrl), _cancellationToken);

        // Assert
        result.Value.ShouldSatisfyAllConditions(
            content => content.Title.ShouldBe("Autumn school census"),
            content => content.Caption.ShouldBe("Complete your census return"),
            content => content.UnderstandStatuses.ShouldHaveSingleItem().Name.ShouldBe("No_Data"),
            content => content.SupportService.Url.ShouldBe(new Uri("https://support.example.com")),
            content => content.CallToAction.Label.ShouldBe("Go to COLLECT"),
            content => content.Steps.ShouldHaveSingleItem().Key.ShouldBe("check-census-dates"),
            content =>
                content.Steps[0].Body.ShouldBe("<p>There are two important dates to know.</p>"),
            content => content.Links[0].Title.ShouldBe("Complete the school census"),
            content => content.Links[0].Url.ShouldBe(new Uri("https://guidance.example.com")),
            content =>
                content
                    .Links[0]
                    .Description.ShouldBe("Guidance on what we need for the school census."),
            content => content.Links[0].LastUpdated.ShouldBe(new DateOnly(2026, 10, 13))
        );
    }

    [Fact]
    public async Task Important_dates_are_read_from_the_guidance_json()
    {
        // Arrange
        _mockHttp.When(HttpMethod.Get, _guidanceUrl).Respond(Json, _guidanceContentResponse);
        var client = CreateClient();

        // Act
        var result = await client.GetGuidance(new Uri(_guidanceUrl), _cancellationToken);

        // Assert
        var importantDate = result.Value.ImportantDates.ShouldHaveSingleItem();
        importantDate.ShouldSatisfyAllConditions(
            date => date.Label.ShouldBe("Census day"),
            date => date.Date.ShouldBe(new DateOnly(2026, 10, 1))
        );
    }

    [Fact]
    public async Task Steps_are_put_in_their_order()
    {
        // Arrange
        const string guidanceContent = """
            {
              "title": "Autumn school census",
              "supportService": { "title": "Help", "description": "Contact us", "url": "https://example.com/help" },
              "callToAction": { "label": "Go to COLLECT", "url": "https://example.com/collect" },
              "steps": [
                { "order": 2, "key": "second", "title": "Second", "body": { "content": "<p>2</p>" } },
                { "order": 1, "key": "first", "title": "First", "body": { "content": "<p>1</p>" } }
              ],
              "links": [
                  {"title": "Test", "url": "https://example.com", "description": "Test", "lastUpdated": "2026-10-13"}
              ]
            }
            """;

        _mockHttp.When(HttpMethod.Get, _guidanceUrl).Respond(Json, guidanceContent);
        var client = CreateClient();

        // Act
        var result = await client.GetGuidance(new Uri(_guidanceUrl), _cancellationToken);

        // Assert
        result.Value.Steps.Select(step => step.Key).ShouldBe(["first", "second"]);
    }

    [Fact]
    public async Task Missing_guidance_content_is_returned_as_not_found_and_logged()
    {
        // Arrange
        _mockHttp.When(HttpMethod.Get, _guidanceUrl).Respond(NotFound);
        var client = CreateClient();

        // Act
        var result = await client.GetGuidance(new Uri(_guidanceUrl), _cancellationToken);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.NotFound);
        _logger.LatestRecord.ShouldSatisfyAllConditions(
            log => log.Level.ShouldBe(LogLevel.Warning),
            log => log.GetStructuredStateValue("RequestUri").ShouldBe(_guidanceUrl)
        );
    }

    [Fact]
    public async Task A_failed_guidance_request_fails()
    {
        // Arrange
        _mockHttp.When(HttpMethod.Get, _guidanceUrl).Respond(Forbidden);
        var client = CreateClient();

        // Act
        var act = async () => await client.GetGuidance(new Uri(_guidanceUrl), _cancellationToken);

        // Assert
        var exception = await act.ShouldThrowAsync<RequestFailedException>();
        exception.Status.ShouldBe((int)Forbidden);
    }

    private BlobStorageGuidanceClient CreateClient()
    {
        var config = Options.Create(new GuidanceConfig { AnonymousAccess = true });
        var blobClientOptions = new BlobClientOptions
        {
            Transport = new HttpClientTransport(_mockHttp.ToHttpClient()),
        };

        return new BlobStorageGuidanceClient(
            config,
            Substitute.For<TokenCredential>(),
            blobClientOptions,
            _logger
        );
    }
}
