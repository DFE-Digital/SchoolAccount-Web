using System.Net;
using System.Text.Json;
using Azure;
using Azure.Core;
using Azure.Storage.Blobs;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SchoolAccount.Application.Abstractions.Clients;
using SchoolAccount.Application.Features.Collect.Guidance;
using SchoolAccount.Infrastructure.Config;
using SchoolAccount.SharedKernel;

namespace SchoolAccount.Infrastructure.Clients.Guidance;

public sealed class BlobStorageGuidanceClient(
    IOptions<GuidanceConfig> config,
    TokenCredential credential,
    BlobClientOptions blobClientOptions,
    ILogger<BlobStorageGuidanceClient> logger
) : IGuidanceClient
{
    private static readonly JsonSerializerOptions _guidanceJsonOptions = new(
        JsonSerializerDefaults.Web
    );

    public async Task<Result<GuidanceContent>> GetGuidance(
        Uri guidanceUrl,
        CancellationToken cancellationToken
    )
    {
        GuidanceFileResponse? guidanceFile;

        try
        {
            var guidanceBlob = CreateBlobClient(guidanceUrl);
            var download = await guidanceBlob.DownloadContentAsync(cancellationToken);

            guidanceFile = download.Value.Content.ToObjectFromJson<GuidanceFileResponse>(
                _guidanceJsonOptions
            );
        }
        catch (RequestFailedException exception)
            when (exception.Status == (int)HttpStatusCode.NotFound)
        {
            logger.LogWarning(
                exception,
                "No guidance content was found at {RequestUri}",
                guidanceUrl
            );

            return Result.Failure<GuidanceContent>(
                Error.NotFound(
                    "Guidance.NotFound",
                    $"No guidance content was found at {guidanceUrl}"
                )
            );
        }

        if (guidanceFile is null)
        {
            logger.LogError("Response from {RequestUri} was empty", guidanceUrl);

            throw new Exception("Response from Azure storage was empty");
        }

        return GuidanceMapper.ToContent(guidanceFile);
    }

    private BlobClient CreateBlobClient(Uri guidanceUrl)
    {
        if (config.Value.AnonymousAccess)
        {
            return new BlobClient(guidanceUrl, blobClientOptions);
        }

        return new BlobClient(guidanceUrl, credential, blobClientOptions);
    }
}
