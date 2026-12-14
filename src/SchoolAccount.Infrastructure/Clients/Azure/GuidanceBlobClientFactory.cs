using Azure.Core;
using Azure.Storage.Blobs;
using Microsoft.Extensions.Options;
using SchoolAccount.Infrastructure.Config;

namespace SchoolAccount.Infrastructure.Clients.Azure;

public interface IGuidanceBlobClientFactory
{
    BlobClient Create(Uri guidanceUrl);
}

public sealed class GuidanceBlobClientFactory(
    IOptions<GuidanceConfig> config,
    TokenCredential credential
) : IGuidanceBlobClientFactory
{
    public BlobClient Create(Uri guidanceUrl)
    {
        if (config.Value.AnonymousAccess)
        {
            return new BlobClient(guidanceUrl);
        }

        return new BlobClient(guidanceUrl, credential);
    }
}
