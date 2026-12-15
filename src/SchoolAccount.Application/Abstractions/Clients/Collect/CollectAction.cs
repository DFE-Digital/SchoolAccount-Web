using SchoolAccount.SharedKernel;

namespace SchoolAccount.Application.Abstractions.Clients.Collect;

public record CollectAction
{
    public string ActionName { get; init; }

    public List<CollectActionPhase> Timeline { get; init; }

    public Uri? GuidanceUrl { get; init; }

    public ActionState CurrentState { get; init; }

    public bool Interested { get; init; }
}

public class CollectActionPhase
{
    public string Key { get; init; }

    public DateTimeOffset DateFrom { get; init; }
}
