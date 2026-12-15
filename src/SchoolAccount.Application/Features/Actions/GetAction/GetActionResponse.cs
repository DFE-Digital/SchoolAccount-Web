using SchoolAccount.Application.Abstractions.Clients.Collect;
using SchoolAccount.Application.Abstractions.Clients.Guidance;
using SchoolAccount.SharedKernel;

namespace SchoolAccount.Application.Features.Actions.GetAction;

public record GetActionResponse
{
    public string ActionName { get; init; }

    public List<GetActionResponsePhase> Timeline { get; init; }

    public Uri? GuidanceUrl { get; init; }

    public ActionState CurrentState { get; init; }

    public bool Interested { get; init; }

    public required GuidanceContent Guidance { get; init; }

    public IReadOnlyList<GetActionStatusesResponse> Statuses { get; init; } = [];
}

public class GetActionResponsePhase
{
    public string Key { get; init; }

    public DateTimeOffset DateFrom { get; init; }
}
