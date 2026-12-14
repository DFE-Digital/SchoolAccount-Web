using System.Text.Json.Serialization;
using SchoolAccount.SharedKernel;

namespace SchoolAccount.Infrastructure.Clients.Collect.Actions.GetAction;

public class GetActionApiResponse
{
    public string ActionName { get; init; }

    public IReadOnlyCollection<GetActionApiResponsePhase> Timeline { get; init; }

    public Uri? GuidanceUrl { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter<ActionState>))]
    public ActionState CurrentState { get; init; }

    public bool Interested { get; init; }
}

public class GetActionApiResponsePhase
{
    public string Key { get; init; }

    public DateTimeOffset DateFrom { get; init; }
}
