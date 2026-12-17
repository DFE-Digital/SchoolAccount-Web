using SchoolAccount.SharedKernel;
using SchoolAccount.SharedKernel.Authentication;

namespace SchoolAccount.Application.Abstractions.Clients.RegisteredUsers;

public interface IRegisteredUsersClient
{
    /// <summary>
    /// Finds the user with this email address registered at the organisation, by its LAESTAB
    /// or UKPRN, preferring the LAESTAB. Returns a not found error when the user is registered
    /// under neither.
    /// </summary>
    Task<Result<RegisteredUser>> GetRegisteredUser(
        Organisation organisation,
        string emailAddress,
        CancellationToken cancellationToken
    );
}
