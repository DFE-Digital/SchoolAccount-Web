using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using SchoolAccount.Application.Abstractions.Clients;
using SchoolAccount.Application.Features.Collect.CensusStatuses;
using SchoolAccount.Application.Features.Collect.GetCensusJourney.Responses;
using SchoolAccount.Infrastructure.Clients.Collect.CensusJourney;
using SchoolAccount.Infrastructure.Clients.Collect.CensusStatuses;
using SchoolAccount.SharedKernel;
using SchoolAccount.SharedKernel.Authentication;
using static System.Net.Mime.MediaTypeNames.Application;

namespace SchoolAccount.Infrastructure.Clients.Collect;

public sealed class CollectApiClient(HttpClient httpClient, ILogger<CollectApiClient> logger)
    : ICollectApiClient
{
    private const string _statusEndpoint = "/status";
    private const string _censusJourneyEndpoint = "/census/autumn-school-census";

    public async Task<Result<List<GetCensusStatusesResponse>>> GetCensusStatuses(
        string id,
        string emailAddress,
        IReadOnlyList<Organisation> organisations,
        CancellationToken cancellationToken
    )
    {
        var request = CensusStatusMapper.ToApiRequest(id, emailAddress, organisations);
        using var response = await httpClient.PostAsJsonAsync(
            _statusEndpoint,
            request,
            cancellationToken
        );

        if (!response.IsSuccessStatusCode)
        {
            await LogProblem(response, _statusEndpoint);
            response.EnsureSuccessStatusCode();
        }

        var content = await response.Content.ReadFromJsonAsync<GetCensusStatusesApiResponse>(
            cancellationToken
        );

        if (content is null)
        {
            logger.LogError("Response from {RequestUri} was empty", _statusEndpoint);

            throw new Exception("Response from Collect API was empty");
        }

        return content.Details.Select(CensusStatusMapper.ToResponse).ToList();
    }

    public async Task<Result<GetCensusJourneyContentResponse>> GetCensusJourneyContent(
        string id,
        string emailAddress,
        IReadOnlyList<Organisation> organisations,
        CancellationToken cancellationToken
    )
    {
        var request = CensusJourneyMapper.ToApiRequest(id, emailAddress, organisations);
        using var response = await httpClient.PostAsJsonAsync(
            _censusJourneyEndpoint,
            request,
            cancellationToken
        );

        if (!response.IsSuccessStatusCode)
        {
            await LogProblem(response, _censusJourneyEndpoint);
            response.EnsureSuccessStatusCode();
        }

        var apiResponse = await response.Content.ReadFromJsonAsync<GetCensusJourneyApiResponse>(
            cancellationToken
        );

        if (apiResponse is null)
        {
            logger.LogError("Response from {RequestUri} was empty", _censusJourneyEndpoint);

            throw new Exception("Response from Collect API was empty");
        }

        var contentResponse = await httpClient.GetAsync(apiResponse.GuidanceUrl, cancellationToken);

        var guidanceContent =
            await contentResponse.Content.ReadFromJsonAsync<GetCensusJourneyGuidanceContainerResponse>(
                cancellationToken
            );

        if (guidanceContent is null)
        {
            logger.LogError("Response from {RequestUri} was empty", apiResponse.GuidanceUrl);

            throw new Exception("Response from Azure storage was empty");
        }

        return CensusJourneyMapper.ToResponse(apiResponse, guidanceContent);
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
}
