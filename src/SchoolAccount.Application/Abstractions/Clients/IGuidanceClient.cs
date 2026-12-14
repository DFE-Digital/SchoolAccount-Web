using SchoolAccount.Application.Features.Collect.Guidance;
using SchoolAccount.SharedKernel;

namespace SchoolAccount.Application.Abstractions.Clients;

public interface IGuidanceClient
{
    Task<Result<GuidanceContent>> GetGuidance(Uri guidanceUrl, CancellationToken cancellationToken);
}
