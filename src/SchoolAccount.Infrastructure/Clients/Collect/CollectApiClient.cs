using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Azure;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using SchoolAccount.Application.Abstractions.Clients;
using SchoolAccount.Application.Features.Collect.Actions.GetAction;
using SchoolAccount.Application.Features.Collect.CensusStatuses;
using SchoolAccount.Application.Features.Collect.GetCensusJourney.Responses;
using SchoolAccount.Infrastructure.Clients.Azure;
using SchoolAccount.Infrastructure.Clients.Collect.Actions.GetAction;
using SchoolAccount.Infrastructure.Clients.Collect.CensusJourney;
using SchoolAccount.Infrastructure.Clients.Collect.CensusStatuses;
using SchoolAccount.SharedKernel;
using SchoolAccount.SharedKernel.Authentication;
using static System.Net.Mime.MediaTypeNames.Application;

namespace SchoolAccount.Infrastructure.Clients.Collect;

public sealed class CollectApiClient(
    HttpClient httpClient,
    IGuidanceBlobClientFactory guidanceBlobClientFactory,
    ILogger<CollectApiClient> logger
) : ICollectApiClient
{
    private static readonly JsonSerializerOptions _guidanceJsonOptions = new(
        JsonSerializerDefaults.Web
    );

    private const string _actionsBasePath = "/actions";

    public async Task<Result<List<GetCensusStatusesResponse>>> GetCensusStatuses(
        string actionId,
        string id,
        string emailAddress,
        IReadOnlyList<Organisation> organisations,
        CancellationToken cancellationToken
    )
    {
        actionId = WithoutLineBreaks(actionId);
        var statusesEndpoint = $"{ActionEndpoint(actionId)}/statuses";
        var request = CensusStatusMapper.ToApiRequest(id, emailAddress, organisations);
        using var response = await httpClient.PostAsJsonAsync(
            statusesEndpoint,
            request,
            cancellationToken
        );

        if (!response.IsSuccessStatusCode)
        {
            await LogProblem(response, statusesEndpoint);
            response.EnsureSuccessStatusCode();
        }

        var content = await response.Content.ReadFromJsonAsync<GetCensusStatusesApiResponse>(
            cancellationToken
        );

        if (content is null)
        {
            logger.LogError("Response from {RequestUri} was empty", statusesEndpoint);

            throw new Exception("Response from Collect API was empty");
        }

        return content
            .Statuses.Select(status =>
                CensusStatusMapper.ToResponse(status, content.ActionId, organisations)
            )
            .ToList();
    }

    public async Task<Result<GetCensusJourneyContentResponse>> GetCensusJourneyContent(
        string actionId,
        Uri? guidanceUrl,
        string id,
        string emailAddress,
        IReadOnlyList<Organisation> organisations,
        CancellationToken cancellationToken
    )
    {
        actionId = WithoutLineBreaks(actionId);

        if (guidanceUrl is null)
        {
            logger.LogError("No guidance URL was returned for action {ActionId}", actionId);

            throw new Exception($"No guidance URL was returned for action {actionId}");
        }

        var censusEndpoint = $"/census/{Uri.EscapeDataString(actionId)}";
        var request = CensusJourneyMapper.ToApiRequest(id, emailAddress, organisations);
        using var response = await httpClient.PostAsJsonAsync(
            censusEndpoint,
            request,
            cancellationToken
        );

        if (!response.IsSuccessStatusCode)
        {
            await LogProblem(response, censusEndpoint);
            response.EnsureSuccessStatusCode();
        }

        var apiResponse = await response.Content.ReadFromJsonAsync<GetCensusJourneyApiResponse>(
            cancellationToken
        );

        if (apiResponse is null)
        {
            logger.LogError("Response from {RequestUri} was empty", censusEndpoint);

            throw new Exception("Response from Collect API was empty");
        }

        GetCensusJourneyGuidanceContainerResponse? guidanceContent;

        try
        {
            var guidanceBlob = guidanceBlobClientFactory.Create(guidanceUrl);
            var download = await guidanceBlob.DownloadContentAsync(cancellationToken);

            guidanceContent =
                download.Value.Content.ToObjectFromJson<GetCensusJourneyGuidanceContainerResponse>(
                    _guidanceJsonOptions
                );
        }
        catch (RequestFailedException exception)
            when (exception.Status == (int)HttpStatusCode.NotFound)
        {
            logger.LogWarning(
                exception,
                "No guidance content for action {ActionId} was found at {RequestUri}",
                actionId,
                guidanceUrl
            );

            return Result.Failure<GetCensusJourneyContentResponse>(
                Error.NotFound(
                    "Collect.GuidanceNotFound",
                    $"No guidance content was found for action {actionId}"
                )
            );
        }

        if (guidanceContent is null)
        {
            logger.LogError("Response from {RequestUri} was empty", guidanceUrl);

            throw new Exception("Response from Azure storage was empty");
        }

        return CensusJourneyMapper.ToResponse(apiResponse, guidanceContent);
    }

    public async Task<Result<GetActionResponse>> GetAction(
        string actionId,
        string id,
        string emailAddress,
        IReadOnlyList<Organisation> organisations,
        CancellationToken cancellationToken
    )
    {
        actionId = WithoutLineBreaks(actionId);
        var actionEndpoint = ActionEndpoint(actionId);
        var request = GetActionMapper.ToApiRequest(id, emailAddress, organisations);

        using var response = await httpClient.PostAsJsonAsync(
            actionEndpoint,
            request,
            cancellationToken
        );

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            logger.LogWarning("Action {ActionId} was not found", actionId);

            return Result.Failure<GetActionResponse>(
                Error.NotFound("Collect.ActionNotFound", $"Action {actionId} was not found")
            );
        }

        if (!response.IsSuccessStatusCode)
        {
            await LogProblem(response, actionEndpoint);
            response.EnsureSuccessStatusCode();
        }

        var content = await response.Content.ReadFromJsonAsync<GetActionApiResponse>(
            cancellationToken
        );

        if (content is null)
        {
            logger.LogError("Response from {RequestUri} was empty", actionEndpoint);

            throw new Exception("Response from Collect API was empty");
        }

        return GetActionMapper.ToResponse(content);
    }

    private async Task LogProblem(HttpResponseMessage response, string requestUri)
    {
        var statusCode = response.StatusCode;
        var isBadRequest = statusCode == HttpStatusCode.BadRequest;
        var isJson = response.Content.Headers.ContentType?.MediaType is ProblemJson or Json;

        if (!isBadRequest || !isJson)
        {
            return;
        }

        var problemDetails = await ReadProblemDetails(response);

        if (problemDetails is null)
        {
            return;
        }

        if (problemDetails.Errors.Count > 0)
        {
            logger.LogError(
                "Request to {RequestUri} failed validation with {ValidationErrorCount} errors {@ValidationErrors}",
                requestUri,
                problemDetails.Errors.Count,
                problemDetails.Errors
            );
        }
    }

    private static async Task<HttpValidationProblemDetails?> ReadProblemDetails(
        HttpResponseMessage response
    )
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string ActionEndpoint(string actionId)
    {
        return $"{_actionsBasePath}/{Uri.EscapeDataString(actionId)}";
    }

    // The action ID comes from the page URL, so line breaks are removed before it is logged
    private static string WithoutLineBreaks(string value)
    {
        return value
            .Replace("\r", string.Empty, StringComparison.Ordinal)
            .Replace("\n", string.Empty, StringComparison.Ordinal);
    }
}
