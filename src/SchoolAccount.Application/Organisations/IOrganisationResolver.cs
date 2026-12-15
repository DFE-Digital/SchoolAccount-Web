using SchoolAccount.SharedKernel.Authentication;

namespace SchoolAccount.Application.Organisations;

public interface IOrganisationResolver
{
    Task<IReadOnlyList<Organisation>> GetOrganisations(
        Organisation organisation,
        CancellationToken cancellationToken
    );
}
