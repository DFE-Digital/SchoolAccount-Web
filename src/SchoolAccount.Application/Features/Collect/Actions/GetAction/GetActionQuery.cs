using SchoolAccount.Application.Abstractions.Messaging;

namespace SchoolAccount.Application.Features.Collect.Actions.GetAction;

public record GetActionQuery : IQuery<GetActionResponse>
{
    public string ActionId { get; init; }
}
