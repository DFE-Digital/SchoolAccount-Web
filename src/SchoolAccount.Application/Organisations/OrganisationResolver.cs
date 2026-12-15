using SchoolAccount.Application.Abstractions.Clients.Academies;
using SchoolAccount.SharedKernel.Authentication;
using static SchoolAccount.Application.Organisations.OrganisationMapper;

namespace SchoolAccount.Application.Organisations;

public sealed class OrganisationResolver(IAcademiesApiClient academiesApiClient)
    : IOrganisationResolver
{
    public async Task<IReadOnlyList<Organisation>> GetOrganisations(
        Organisation organisation,
        CancellationToken cancellationToken
    )
    {
        if (organisation.IsEstablishment)
        {
            return [organisation];
        }

        var trustEstablishments = await GetEstablishmentsFromTrust(
            organisation.Ukprn,
            cancellationToken
        );

        return trustEstablishments.Any() ? trustEstablishments : [organisation];
    }

    private async Task<IReadOnlyList<Organisation>> GetEstablishmentsFromTrust(
        string? ukprn,
        CancellationToken cancellationToken
    )
    {
        if (string.IsNullOrEmpty(ukprn))
        {
            return [];
        }

        var result = await academiesApiClient.GetTrustDetails(ukprn, cancellationToken);
        if (!result.IsSuccess)
        {
            return [];
        }

        return result.Value.Establishments.Select(TrustEstablishmentToOrganisation).ToList();
    }
}
