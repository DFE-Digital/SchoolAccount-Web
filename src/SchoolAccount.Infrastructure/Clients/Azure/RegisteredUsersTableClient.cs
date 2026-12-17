using System.Diagnostics.CodeAnalysis;
using Azure;
using Azure.Data.Tables;
using Microsoft.Extensions.Azure;
using SchoolAccount.Application.Abstractions.Clients.RegisteredUsers;
using SchoolAccount.SharedKernel;
using SchoolAccount.SharedKernel.Authentication;

namespace SchoolAccount.Infrastructure.Clients.Azure;

/// <summary>
/// Reads the RegisteredUsers table. Each row is keyed by the lowercased email and either the
/// school's LAESTAB (7 digits) or the organisation's UKPRN (8 digits), so the two never clash.
/// </summary>
public class RegisteredUsersTableClient(IAzureClientFactory<TableClient> tableClientFactory)
    : IRegisteredUsersClient
{
    public const string TableName = "RegisteredUsers";

    private readonly TableClient _tableClient = tableClientFactory.CreateClient(TableName);

    [SuppressMessage(
        "Globalization",
        "CA1308:Normalize strings to uppercase",
        Justification = "The RegisteredUsers table is keyed by the lowercased email address."
    )]
    public async Task<Result<RegisteredUser>> GetRegisteredUser(
        Organisation organisation,
        string emailAddress,
        CancellationToken cancellationToken
    )
    {
        string[] organisationKeys =
        [
            .. new[] { organisation.Laestab, organisation.Ukprn }
                .OfType<string>()
                .Where(key => !string.IsNullOrWhiteSpace(key)),
        ];

        if (organisationKeys.Length == 0)
        {
            return NotRegistered();
        }

        try
        {
            var partitionKey = emailAddress.ToLowerInvariant();
            var filter = TableClient.CreateQueryFilter($"PartitionKey eq {partitionKey}");
            var rowKeyFilter = string.Join(
                " or ",
                organisationKeys.Select(key => TableClient.CreateQueryFilter($"RowKey eq {key}"))
            );

            var entities = new List<RegisteredUserEntity>();
            await foreach (
                var entity in _tableClient.QueryAsync<RegisteredUserEntity>(
                    $"{filter} and ({rowKeyFilter})",
                    cancellationToken: cancellationToken
                )
            )
            {
                entities.Add(entity);
            }

            var match = organisationKeys
                .Select(key => entities.Find(entity => entity.RowKey == key))
                .FirstOrDefault(entity => entity is not null);

            if (match is null)
            {
                return NotRegistered();
            }

            return new RegisteredUser
            {
                EmailAddress = match.Email,
                OrganisationKey = match.RowKey,
                GuidanceVariant = match.GuidanceVariant,
            };
        }
        catch (Exception ex) when (ex is RequestFailedException or AggregateException)
        {
            return Result.Failure<RegisteredUser>(
                Error.Failure(
                    "RegisteredUsers.Unavailable",
                    $"Failed to read registered users: {ex.Message}"
                )
            );
        }
    }

    private static Result<RegisteredUser> NotRegistered()
    {
        return Result.Failure<RegisteredUser>(
            Error.NotFound(
                "RegisteredUsers.NotFound",
                "The user is not registered at this organisation"
            )
        );
    }
}

public class RegisteredUserEntity : ITableEntity
{
    public string Email { get; init; }
    public string? GuidanceVariant { get; init; }
    public string PartitionKey { get; set; }
    public string RowKey { get; set; }
    public DateTimeOffset? Timestamp { get; set; }
    public ETag ETag { get; set; }
}
