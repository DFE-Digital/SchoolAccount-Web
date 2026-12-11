using SchoolAccount.SharedKernel;

namespace SchoolAccount.Application.Features.Collect.Actions.GetAction;

public class GetActionResponse
{
    public string ActionName { get; init; }

    public List<GetActionResponsePhase> Timeline { get; init; }

    public Uri? GuidanceUrl { get; init; }

    public PhaseState CurrentState { get; init; }
}

public class GetActionResponsePhase
{
    public string Key { get; init; }

    public PhaseState State { get; init; }

    public DateTimeOffset DateFrom { get; init; }
}
