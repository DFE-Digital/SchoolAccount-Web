namespace SchoolAccount.Application.Abstractions.Clients.RegisteredUsers;

public record RegisteredUser
{
    public required string EmailAddress { get; init; }

    /// <summary>
    /// The LAESTAB or UKPRN the user is registered under.
    /// </summary>
    public required string OrganisationKey { get; init; }

    public string? GuidanceVariant { get; init; }
}
