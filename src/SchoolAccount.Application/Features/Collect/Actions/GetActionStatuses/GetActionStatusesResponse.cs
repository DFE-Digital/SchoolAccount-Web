namespace SchoolAccount.Application.Features.Collect.Actions.GetActionStatuses;

public record GetActionStatusesResponse
{
    public string Id { get; init; }
    public string SchoolName { get; init; }
    public bool Interesting { get; init; }
    public IReadOnlyList<GetActionStatusesResponseAction> Actions { get; init; } = [];
}

public record GetActionStatusesResponseAction
{
    public string Name { get; init; }
    public GetActionStatusesResponseStatus Status { get; init; }
    public int? Errors { get; init; }
    public int? Queries { get; init; }
    public DateTime? UpdatedAt { get; init; }
}

public record GetActionStatusesResponseStatus
{
    public string Name { get; init; }
}
