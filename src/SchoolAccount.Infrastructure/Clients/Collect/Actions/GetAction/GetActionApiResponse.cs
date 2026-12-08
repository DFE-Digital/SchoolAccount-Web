using SchoolAccount.SharedKernel;

namespace SchoolAccount.Infrastructure.Clients.Collect.Actions.GetAction;

public class GetActionApiResponse
{
    public string ActionName { get; init; }

    public IReadOnlyCollection<GetActionApiResponsePhase> Timeline { get; init; }
}

public class GetActionApiResponsePhase
{
    public string Key { get; init; }

    public PhaseState State { get; init; }

    public DateTimeOffset DateFrom { get; init; }
}
