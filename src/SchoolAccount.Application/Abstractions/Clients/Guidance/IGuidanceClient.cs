using SchoolAccount.SharedKernel;

namespace SchoolAccount.Application.Abstractions.Clients.Guidance;

public interface IGuidanceClient
{
    Task<Result<GuidanceContent>> GetGuidance(Uri guidanceUrl, CancellationToken cancellationToken);
}
