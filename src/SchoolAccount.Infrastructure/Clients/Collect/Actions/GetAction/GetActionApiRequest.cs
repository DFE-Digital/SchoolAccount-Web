using SchoolAccount.SharedKernel.Authentication;

namespace SchoolAccount.Infrastructure.Clients.Collect.Actions.GetAction;

public class GetActionApiRequest
{
    public string Id { get; init; }

    public string Email { get; init; }

    public IReadOnlyList<Organisation> Organisations { get; init; }
}
