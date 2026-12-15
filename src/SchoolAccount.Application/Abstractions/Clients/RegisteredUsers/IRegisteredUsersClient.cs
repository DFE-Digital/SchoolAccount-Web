using SchoolAccount.SharedKernel;

namespace SchoolAccount.Application.Abstractions.Clients.RegisteredUsers;

public interface IRegisteredUsersClient
{
    /// <summary>
    /// Finds the user registered at the organisation with this LAESTAB or UKPRN, preferring
    /// the LAESTAB. Returns a not found error when the user is registered under neither.
    /// </summary>
    Task<Result<RegisteredUser>> GetRegisteredUser(
        string emailAddress,
        string? laestab,
        string? ukprn,
        CancellationToken cancellationToken
    );
}
