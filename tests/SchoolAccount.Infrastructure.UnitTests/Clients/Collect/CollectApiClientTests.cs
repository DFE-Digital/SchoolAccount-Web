using System.Net;
using System.Text;
using Azure;
using Azure.Core.Pipeline;
using Azure.Storage.Blobs;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using NSubstitute;
using RichardSzalay.MockHttp;
using SchoolAccount.Infrastructure.Clients.Azure;
using SchoolAccount.Infrastructure.Clients.Collect;
using SchoolAccount.SharedKernel;
using SchoolAccount.SharedKernel.Authentication;
using Shouldly;
using static System.Net.HttpStatusCode;
using static System.Net.Mime.MediaTypeNames.Application;

namespace SchoolAccount.Infrastructure.UnitTests.Clients.Collect;

public class CollectApiClientTests : IDisposable
{
    private const string _baseAddress = "http://localhost";
    private const string _nullResponse = "null";

    private const string _statusesEndpoint = "/actions/test-action-id/statuses";
    private const string _censusJourneyEndpoint = "/census/test-action-id";
    private const string _actionId = "test-action-id";
    private const string _actionEndpoint = "/actions/test-action-id";

    private const string _validValidationErrorResponse = """
        {
          "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
          "title": "One or more validation errors occurred.",
          "status": 400,
          "errors": {
            "Email": [
              "The Email field is required."
            ]
          }
        }
        """;

    private const string _invalidValidationErrorResponse = """ { "type": "invalid" """;

    private const string _validActionResponse = """
        {
          "actionName": "Autumn School Census",
          "timeline": [
            { "key": "Open", "dateFrom": "2026-10-01T09:00:00+00:00" },
            { "key": "Closed", "dateFrom": "2026-12-18T17:00:00+00:00" }
          ],
          "guidanceUrl": "https://example.com/guidance",
          "currentState": "Open",
          "interested": true
        }
        """;

    private const string _guidanceUrl =
        "https://guidance.example.com/schoolaccount-guidance-content/SchoolCensus2026_Autumn.json";

    private const string _guidanceContentResponse = """
        {
          "title": "Autumn school census",
          "caption": "Complete your census return",
          "overview": "The school census collects pupil and school data.",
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
          ]
        }
        """;

    private readonly CancellationToken _cancellationToken = TestContext.Current.CancellationToken;
    private readonly FakeLogger<CollectApiClient> _logger = new();
    private readonly MockHttpMessageHandler _mockHttp = new();
    private readonly IGuidanceBlobClientFactory _guidanceBlobClientFactory =
        Substitute.For<IGuidanceBlobClientFactory>();

    public void Dispose()
    {
        _mockHttp.Dispose();
        GC.SuppressFinalize(this);
    }

    // GetCensusStatuses

    [Fact]
    public async Task Census_statuses_are_mapped_from_the_api_response()
    {
        // Arrange
        const string responseBody = """
            {
              "actionId": "test-action-id",
              "statuses": [
                { "organisationId": "123", "status": "Loaded_and_Validated", "errors": 1, "queries": 2 }
              ]
            }
            """;

        var client = ClientRespondingWith(OK, Json, responseBody);

        // Act
        var result = await client.GetCensusStatuses(
            _actionId,
            string.Empty,
            string.Empty,
            [
                new Organisation
                {
                    Id = "123",
                    Name = "Test School",
                    Category = new Category { Id = "001", Name = "Establishment" },
                },
            ],
            _cancellationToken
        );

        // Assert
        result.IsSuccess.ShouldBeTrue();
        var censusStatus = result.Value.ShouldHaveSingleItem();

        censusStatus.ShouldSatisfyAllConditions(
            status => status.Id.ShouldBe("123"),
            status => status.SchoolName.ShouldBe("Test School"),
            status => status.Interesting.ShouldBeTrue(),
            status => status.Actions.ShouldHaveSingleItem().Name.ShouldBe("test-action-id"),
            status => status.Actions[0].Status.Name.ShouldBe("Loaded_and_Validated"),
            status => status.Actions[0].Errors.ShouldBe(1),
            status => status.Actions[0].Queries.ShouldBe(2)
        );
    }

    [Fact]
    public async Task A_validation_error_response_fails_the_request()
    {
        // Arrange
        var client = ClientRespondingWith(BadRequest, ProblemJson, _validValidationErrorResponse);

        // Act
        var act = async () =>
            await client.GetCensusStatuses(
                _actionId,
                string.Empty,
                string.Empty,
                [],
                _cancellationToken
            );

        // Assert
        await act.ShouldThrowAsync<HttpRequestException>();
    }

    [Fact]
    public async Task Validation_errors_are_logged()
    {
        // Arrange
        var client = ClientRespondingWith(BadRequest, ProblemJson, _validValidationErrorResponse);

        // Act
        await Should.ThrowAsync<HttpRequestException>(() =>
            client.GetCensusStatuses(_actionId, string.Empty, string.Empty, [], _cancellationToken)
        );

        // Assert
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();

        record.ShouldSatisfyAllConditions(
            log => log.Level.ShouldBe(LogLevel.Error),
            log => log.GetStructuredStateValue("ValidationErrorCount").ShouldBe("1"),
            log => log.GetStructuredStateValue("@ValidationErrors").ShouldNotBeNull()
        );
    }

    [Fact]
    public async Task An_empty_response_fails_the_request()
    {
        // Arrange
        var client = ClientRespondingWith(Accepted, Json, _nullResponse);

        // Act
        var act = async () =>
            await client.GetCensusStatuses(
                _actionId,
                string.Empty,
                string.Empty,
                [],
                _cancellationToken
            );

        // Assert
        await act.ShouldThrowAsync<Exception>();
    }

    [Fact]
    public async Task An_empty_response_is_logged()
    {
        // Arrange
        var client = ClientRespondingWith(Accepted, Json, _nullResponse);

        // Act
        var act = async () =>
            await client.GetCensusStatuses(
                _actionId,
                string.Empty,
                string.Empty,
                [],
                _cancellationToken
            );
        await act.ShouldThrowAsync<Exception>();

        // Assert
        _logger.Collector.Count.ShouldBe(1);
        _logger.ShouldSatisfyAllConditions(
            logger => logger.Collector.LatestRecord.Level.ShouldBe(LogLevel.Error),
            logger => logger.Collector.LatestRecord.StructuredState.ShouldNotBeNull(),
            logger =>
                logger.LatestRecord.Message.ShouldContain(
                    $"Response from {_statusesEndpoint} was empty"
                )
        );
    }

    [Fact]
    public async Task A_non_json_response_fails_the_request_with_no_logs()
    {
        // Arrange
        var client = ClientRespondingWith(BadRequest, Pdf, _nullResponse);

        // Act
        var act = async () =>
            await client.GetCensusStatuses(
                _actionId,
                string.Empty,
                string.Empty,
                [],
                _cancellationToken
            );

        // Assert
        await act.ShouldThrowAsync<HttpRequestException>();
        _logger.Collector.Count.ShouldBe(0);
    }

    [Fact]
    public async Task Null_problem_details_fails_the_request_with_no_logs()
    {
        // Arrange
        var client = ClientRespondingWith(BadRequest, ProblemJson, _nullResponse);

        // Act
        var act = async () =>
            await client.GetCensusStatuses(
                _actionId,
                string.Empty,
                string.Empty,
                [],
                _cancellationToken
            );

        // Assert
        await act.ShouldThrowAsync<HttpRequestException>();
        _logger.Collector.Count.ShouldBe(0);
    }

    [Fact]
    public async Task A_failed_request_that_is_not_a_bad_request_fails_the_request_with_no_logs()
    {
        // Arrange
        var client = ClientRespondingWith(InternalServerError, Json, _nullResponse);

        // Act
        var act = async () =>
            await client.GetCensusStatuses(
                _actionId,
                string.Empty,
                string.Empty,
                [],
                _cancellationToken
            );

        // Assert
        await act.ShouldThrowAsync<HttpRequestException>();
        _logger.Collector.Count.ShouldBe(0);
    }

    [Fact]
    public async Task A_failed_request_with_invalid_validation_problem_details_json_fails_the_request_with_no_logs()
    {
        // Arrange
        var client = ClientRespondingWith(BadRequest, ProblemJson, _invalidValidationErrorResponse);

        // Act
        var act = async () =>
            await client.GetCensusStatuses(
                _actionId,
                string.Empty,
                string.Empty,
                [],
                _cancellationToken
            );

        // Assert
        act.ShouldThrow<HttpRequestException>();
        _logger.Collector.Count.ShouldBe(0);
    }

    [Fact]
    public async Task A_census_journey_validation_error_response_fails_the_request()
    {
        // Arrange
        var client = ClientRespondingWith(
            BadRequest,
            ProblemJson,
            _validValidationErrorResponse,
            _censusJourneyEndpoint
        );

        // Act
        var act = async () =>
            await client.GetCensusJourneyContent(
                _actionId,
                new Uri(_guidanceUrl),
                string.Empty,
                string.Empty,
                [],
                _cancellationToken
            );

        // Assert
        await act.ShouldThrowAsync<HttpRequestException>();
    }

    [Fact]
    public async Task Census_journey_validation_errors_are_logged_against_the_census_journey_endpoint()
    {
        // Arrange
        var client = ClientRespondingWith(
            BadRequest,
            ProblemJson,
            _validValidationErrorResponse,
            _censusJourneyEndpoint
        );

        // Act
        await Should.ThrowAsync<HttpRequestException>(() =>
            client.GetCensusJourneyContent(
                _actionId,
                new Uri(_guidanceUrl),
                string.Empty,
                string.Empty,
                [],
                _cancellationToken
            )
        );

        // Assert
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();

        record.ShouldSatisfyAllConditions(
            log => log.Level.ShouldBe(LogLevel.Error),
            log => log.GetStructuredStateValue("RequestUri").ShouldBe(_censusJourneyEndpoint),
            log => log.GetStructuredStateValue("ValidationErrorCount").ShouldBe("1")
        );
    }

    [Fact]
    public async Task An_empty_census_journey_response_fails_the_request_and_is_logged()
    {
        // Arrange
        var client = ClientRespondingWith(Accepted, Json, _nullResponse, _censusJourneyEndpoint);

        // Act
        var act = async () =>
            await client.GetCensusJourneyContent(
                _actionId,
                new Uri(_guidanceUrl),
                string.Empty,
                string.Empty,
                [],
                _cancellationToken
            );

        // Assert
        await act.ShouldThrowAsync<Exception>();
        _logger.Collector.Count.ShouldBe(1);
        _logger.ShouldSatisfyAllConditions(
            logger => logger.LatestRecord.Level.ShouldBe(LogLevel.Error),
            logger =>
                logger.LatestRecord.Message.ShouldContain(
                    $"Response from {_censusJourneyEndpoint} was empty"
                )
        );
    }

    [Fact]
    public async Task Census_journey_content_is_read_from_the_guidance_json()
    {
        // Arrange
        _mockHttp
            .When(HttpMethod.Post, $"{_baseAddress}{_censusJourneyEndpoint}")
            .Respond(Json, """{ "status": { "label": "Not Started" } }""");
        _mockHttp.When(HttpMethod.Get, _guidanceUrl).Respond(Json, _guidanceContentResponse);
        var client = CreateClient();

        // Act
        var result = await client.GetCensusJourneyContent(
            _actionId,
            new Uri(_guidanceUrl),
            string.Empty,
            string.Empty,
            [],
            _cancellationToken
        );

        // Assert
        result.Value.ShouldSatisfyAllConditions(
            content => content.Title.ShouldBe("Autumn school census"),
            content => content.UnderstandStatuses.ShouldHaveSingleItem().Name.ShouldBe("No_Data"),
            content => content.CallToAction.Label.ShouldBe("Go to COLLECT"),
            content => content.StepByStep.ShouldHaveSingleItem().Key.ShouldBe("check-census-dates"),
            content =>
                content.StepByStep[0].Body.ShouldBe("<p>There are two important dates to know.</p>")
        );
    }

    [Fact]
    public async Task Census_journey_steps_are_put_in_their_order()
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
              ]
            }
            """;
        _mockHttp
            .When(HttpMethod.Post, $"{_baseAddress}{_censusJourneyEndpoint}")
            .Respond(Json, """{ "status": { "label": "Not Started" } }""");
        _mockHttp.When(HttpMethod.Get, _guidanceUrl).Respond(Json, guidanceContent);
        var client = CreateClient();

        // Act
        var result = await client.GetCensusJourneyContent(
            _actionId,
            new Uri(_guidanceUrl),
            string.Empty,
            string.Empty,
            [],
            _cancellationToken
        );

        // Assert
        result.Value.StepByStep.Select(step => step.Key).ShouldBe(["first", "second"]);
    }

    [Fact]
    public async Task Census_journey_content_without_a_guidance_url_fails_and_is_logged()
    {
        // Arrange
        var client = CreateClient();

        // Act
        var act = async () =>
            await client.GetCensusJourneyContent(
                _actionId,
                null,
                string.Empty,
                string.Empty,
                [],
                _cancellationToken
            );

        // Assert
        await act.ShouldThrowAsync<Exception>();
        _logger.LatestRecord.ShouldSatisfyAllConditions(
            log => log.Level.ShouldBe(LogLevel.Error),
            log => log.Message.ShouldContain("No guidance URL"),
            log => log.GetStructuredStateValue("ActionId").ShouldBe(_actionId)
        );
    }

    [Fact]
    public async Task Missing_guidance_content_is_returned_as_not_found_and_logged()
    {
        // Arrange
        _mockHttp
            .When(HttpMethod.Post, $"{_baseAddress}{_censusJourneyEndpoint}")
            .Respond(Json, """{ "status": { "label": "Not Started" } }""");
        _mockHttp.When(HttpMethod.Get, _guidanceUrl).Respond(NotFound);
        var client = CreateClient();

        // Act
        var result = await client.GetCensusJourneyContent(
            _actionId,
            new Uri(_guidanceUrl),
            string.Empty,
            string.Empty,
            [],
            _cancellationToken
        );

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.NotFound);
        _logger.LatestRecord.ShouldSatisfyAllConditions(
            log => log.Level.ShouldBe(LogLevel.Warning),
            log => log.GetStructuredStateValue("ActionId").ShouldBe(_actionId),
            log => log.GetStructuredStateValue("RequestUri").ShouldBe(_guidanceUrl)
        );
    }

    [Fact]
    public async Task A_failed_guidance_request_fails()
    {
        // Arrange
        _mockHttp
            .When(HttpMethod.Post, $"{_baseAddress}{_censusJourneyEndpoint}")
            .Respond(Json, """{ "status": { "label": "Not Started" } }""");
        _mockHttp.When(HttpMethod.Get, _guidanceUrl).Respond(Forbidden);
        var client = CreateClient();

        // Act
        var act = async () =>
            await client.GetCensusJourneyContent(
                _actionId,
                new Uri(_guidanceUrl),
                string.Empty,
                string.Empty,
                [],
                _cancellationToken
            );

        // Assert
        var exception = await act.ShouldThrowAsync<RequestFailedException>();
        exception.Status.ShouldBe((int)Forbidden);
    }

    [Fact]
    public async Task An_action_is_mapped_from_the_api_response()
    {
        // Arrange
        var client = ClientRespondingWith(OK, Json, _validActionResponse, _actionEndpoint);

        // Act
        var result = await client.GetAction(
            _actionId,
            string.Empty,
            string.Empty,
            [],
            _cancellationToken
        );

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldSatisfyAllConditions(
            action => action.ActionName.ShouldBe("Autumn School Census"),
            action => action.GuidanceUrl.ShouldBe(new Uri("https://example.com/guidance")),
            action => action.CurrentState.ShouldBe(ActionState.Open),
            action => action.Interested.ShouldBeTrue(),
            action => action.Timeline.Count.ShouldBe(2),
            action => action.Timeline[0].Key.ShouldBe("Open"),
            action =>
                action
                    .Timeline[0]
                    .DateFrom.ShouldBe(new DateTimeOffset(2026, 10, 1, 9, 0, 0, TimeSpan.Zero)),
            action => action.Timeline[1].Key.ShouldBe("Closed")
        );
    }

    [Theory]
    [InlineData("Upcoming", ActionState.Upcoming)]
    [InlineData("Familiarisation", ActionState.Familiarisation)]
    [InlineData("Open", ActionState.Open)]
    [InlineData("Closed", ActionState.Closed)]
    public async Task Every_current_state_of_an_action_is_read(
        string currentState,
        ActionState expected
    )
    {
        // Arrange
        var responseBody = _validActionResponse.Replace(
            "\"currentState\": \"Open\"",
            $"\"currentState\": \"{currentState}\""
        );
        var client = ClientRespondingWith(OK, Json, responseBody, _actionEndpoint);

        // Act
        var result = await client.GetAction(
            _actionId,
            string.Empty,
            string.Empty,
            [],
            _cancellationToken
        );

        // Assert
        result.Value.CurrentState.ShouldBe(expected);
    }

    [Fact]
    public async Task The_action_is_requested_with_a_post_carrying_the_user()
    {
        // Arrange
        string? requestBody = null;
        _mockHttp
            .Expect(HttpMethod.Post, $"{_baseAddress}{_actionEndpoint}")
            .Respond(async request =>
            {
                requestBody = await request.Content!.ReadAsStringAsync(_cancellationToken);
                return new HttpResponseMessage(OK)
                {
                    Content = new StringContent(_validActionResponse, Encoding.UTF8, Json),
                };
            });

        var client = CreateClient();

        // Act
        await client.GetAction(
            _actionId,
            "test-user-id",
            "test-user@example.com",
            [
                new Organisation
                {
                    Id = "test-org-id",
                    Name = "Test School",
                    Category = new Category { Id = "001", Name = "Establishment" },
                },
            ],
            _cancellationToken
        );

        // Assert
        _mockHttp.VerifyNoOutstandingExpectation();
        requestBody
            .ShouldNotBeNull()
            .ShouldSatisfyAllConditions(
                body => body.ShouldContain("\"email\":\"test-user@example.com\""),
                body => body.ShouldContain("\"id\":\"test-org-id\"")
            );
    }

    [Fact]
    public async Task The_action_id_is_escaped_in_the_request_path()
    {
        // Arrange
        _mockHttp
            .Expect(HttpMethod.Post, $"{_baseAddress}/actions/action%20id")
            .Respond(OK, Json, _validActionResponse);

        var client = CreateClient();

        // Act
        await client.GetAction("action id", string.Empty, string.Empty, [], _cancellationToken);

        // Assert
        _mockHttp.VerifyNoOutstandingExpectation();
    }

    [Fact]
    public async Task Line_breaks_are_removed_from_the_action_id_before_it_is_logged()
    {
        // Arrange
        var client = ClientRespondingWith(NotFound, ProblemJson, "{}", _actionEndpoint);

        // Act
        await client.GetAction(
            $"test-action\r\n-id",
            string.Empty,
            string.Empty,
            [],
            _cancellationToken
        );

        // Assert
        _logger
            .Collector.GetSnapshot()
            .ShouldHaveSingleItem()
            .GetStructuredStateValue("ActionId")
            .ShouldBe(_actionId);
    }

    [Fact]
    public async Task An_unknown_action_is_returned_as_not_found_and_logged()
    {
        // Arrange
        var client = ClientRespondingWith(NotFound, ProblemJson, "{}", _actionEndpoint);

        // Act
        var result = await client.GetAction(
            _actionId,
            string.Empty,
            string.Empty,
            [],
            _cancellationToken
        );

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.NotFound);

        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.ShouldSatisfyAllConditions(
            log => log.Level.ShouldBe(LogLevel.Warning),
            log => log.GetStructuredStateValue("ActionId").ShouldBe(_actionId)
        );
    }

    [Fact]
    public async Task An_action_validation_error_response_fails_the_request()
    {
        // Arrange
        var client = ClientRespondingWith(
            BadRequest,
            ProblemJson,
            _validValidationErrorResponse,
            _actionEndpoint
        );

        // Act
        var act = async () =>
            await client.GetAction(_actionId, string.Empty, string.Empty, [], _cancellationToken);

        // Assert
        await act.ShouldThrowAsync<HttpRequestException>();
    }

    [Fact]
    public async Task Action_validation_errors_are_logged_against_the_action_endpoint()
    {
        // Arrange
        var client = ClientRespondingWith(
            BadRequest,
            ProblemJson,
            _validValidationErrorResponse,
            _actionEndpoint
        );

        // Act
        await Should.ThrowAsync<HttpRequestException>(() =>
            client.GetAction(_actionId, string.Empty, string.Empty, [], _cancellationToken)
        );

        // Assert
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();

        record.ShouldSatisfyAllConditions(
            log => log.Level.ShouldBe(LogLevel.Error),
            log => log.GetStructuredStateValue("RequestUri").ShouldBe(_actionEndpoint),
            log => log.GetStructuredStateValue("ValidationErrorCount").ShouldBe("1")
        );
    }

    [Fact]
    public async Task An_empty_action_response_fails_the_request_and_is_logged()
    {
        // Arrange
        var client = ClientRespondingWith(Accepted, Json, _nullResponse, _actionEndpoint);

        // Act
        var act = async () =>
            await client.GetAction(_actionId, string.Empty, string.Empty, [], _cancellationToken);

        // Assert
        await act.ShouldThrowAsync<Exception>();
        _logger.Collector.Count.ShouldBe(1);
        _logger.ShouldSatisfyAllConditions(
            logger => logger.LatestRecord.Level.ShouldBe(LogLevel.Error),
            logger =>
                logger.LatestRecord.Message.ShouldContain(
                    $"Response from {_actionEndpoint} was empty"
                )
        );
    }

    private CollectApiClient ClientRespondingWith(
        HttpStatusCode statusCode,
        string mediaType,
        string content,
        string endpoint = _statusesEndpoint
    )
    {
        _mockHttp
            .When(HttpMethod.Post, $"{_baseAddress}{endpoint}")
            .Respond(statusCode, mediaType, content);

        return CreateClient();
    }

    private CollectApiClient CreateClient()
    {
        // The guidance blob is read through the same mock handler as the Collect API
        _guidanceBlobClientFactory
            .Create(Arg.Any<Uri>())
            .Returns(call => new BlobClient(
                call.Arg<Uri>(),
                new BlobClientOptions
                {
                    Transport = new HttpClientTransport(_mockHttp.ToHttpClient()),
                }
            ));

        return new CollectApiClient(CreateHttpClient(), _guidanceBlobClientFactory, _logger);
    }

    private HttpClient CreateHttpClient()
    {
        var httpClient = _mockHttp.ToHttpClient();
        httpClient.BaseAddress = new Uri(_baseAddress);

        return httpClient;
    }
}
