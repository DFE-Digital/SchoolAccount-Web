using SchoolAccount.Application.Abstractions.Messaging;
using SchoolAccount.SharedKernel.Authentication;

namespace SchoolAccount.Application.Features.Collect.CensusStatuses;

public record GetCensusStatusesQuery : IQuery<List<GetCensusStatusesResponse>>
{
    public string ActionId { get; init; }

    public string Id { get; init; }

    public string EmailAddress { get; init; }

    public IReadOnlyList<Organisation> Organisations { get; init; } = [];
}
