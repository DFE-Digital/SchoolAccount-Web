using Azure;
using Azure.Data.Tables;
using Microsoft.Extensions.Azure;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using SchoolAccount.Infrastructure.Clients.Azure;
using SchoolAccount.SharedKernel;
using Shouldly;

namespace SchoolAccount.Infrastructure.UnitTests.Clients.Azure;

public class RegisteredUsersTableClientTests
{
    private const string Laestab = "3526913";
    private const string Ukprn = "10012345";
    private const string EmailAddress = "jo.bloggs@example.com";

    private readonly CancellationToken _cancellationToken = TestContext.Current.CancellationToken;
    private readonly TableClient _tableClient = Substitute.For<TableClient>();
    private readonly RegisteredUsersTableClient _client;

    public RegisteredUsersTableClientTests()
    {
        var tableClientFactory = Substitute.For<IAzureClientFactory<TableClient>>();
        tableClientFactory.CreateClient(RegisteredUsersTableClient.TableName).Returns(_tableClient);
        _client = new RegisteredUsersTableClient(tableClientFactory);
    }

    [Fact]
    public async Task Returns_the_row_for_the_user_at_the_school()
    {
        // Arrange
        TableHas(Row(Laestab, "links"));

        // Act
        var result = await _client.GetRegisteredUser(
            EmailAddress,
            Laestab,
            Ukprn,
            _cancellationToken
        );

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.EmailAddress.ShouldBe(EmailAddress);
        result.Value.OrganisationKey.ShouldBe(Laestab);
        result.Value.GuidanceVariant.ShouldBe("links");
    }

    [Fact]
    public async Task Returns_the_row_for_the_ukprn_when_there_is_none_for_the_laestab()
    {
        // Arrange
        TableHas(Row(Ukprn, "links"));

        // Act
        var result = await _client.GetRegisteredUser(
            EmailAddress,
            Laestab,
            Ukprn,
            _cancellationToken
        );

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.OrganisationKey.ShouldBe(Ukprn);
    }

    [Fact]
    public async Task Prefers_the_laestab_row_when_the_user_is_registered_under_both()
    {
        // Arrange
        TableHas(Row(Ukprn, "links"), Row(Laestab, "step-by-step"));

        // Act
        var result = await _client.GetRegisteredUser(
            EmailAddress,
            Laestab,
            Ukprn,
            _cancellationToken
        );

        // Assert
        result.Value.OrganisationKey.ShouldBe(Laestab);
        result.Value.GuidanceVariant.ShouldBe("step-by-step");
    }

    [Fact]
    public async Task Queries_the_lowercased_email_partition_for_the_laestab_and_ukprn()
    {
        // Arrange
        TableHas();

        // Act
        await _client.GetRegisteredUser(
            "Jo.Bloggs@example.com",
            Laestab,
            Ukprn,
            _cancellationToken
        );

        // Assert
        _tableClient
            .Received(1)
            .QueryAsync<RegisteredUserEntity>(
                $"PartitionKey eq '{EmailAddress}' and (RowKey eq '{Laestab}' or RowKey eq '{Ukprn}')",
                Arg.Any<int?>(),
                Arg.Any<IEnumerable<string>>(),
                Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public async Task Queries_only_the_ukprn_for_an_organisation_with_no_laestab()
    {
        // Arrange
        TableHas(Row(Ukprn, "links"));

        // Act
        var result = await _client.GetRegisteredUser(
            EmailAddress,
            laestab: null,
            Ukprn,
            _cancellationToken
        );

        // Assert
        result.Value.OrganisationKey.ShouldBe(Ukprn);
        _tableClient
            .Received(1)
            .QueryAsync<RegisteredUserEntity>(
                $"PartitionKey eq '{EmailAddress}' and (RowKey eq '{Ukprn}')",
                Arg.Any<int?>(),
                Arg.Any<IEnumerable<string>>(),
                Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public async Task A_user_with_no_row_for_the_organisation_is_not_found()
    {
        // Arrange
        TableHas();

        // Act
        var result = await _client.GetRegisteredUser(
            EmailAddress,
            Laestab,
            Ukprn,
            _cancellationToken
        );

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact]
    public async Task An_organisation_with_no_laestab_or_ukprn_is_not_found_without_reading_the_table()
    {
        // Act
        var result = await _client.GetRegisteredUser(
            EmailAddress,
            laestab: null,
            ukprn: null,
            _cancellationToken
        );

        // Assert
        result.Error.Type.ShouldBe(ErrorType.NotFound);
        _tableClient
            .DidNotReceive()
            .QueryAsync<RegisteredUserEntity>(
                Arg.Any<string>(),
                Arg.Any<int?>(),
                Arg.Any<IEnumerable<string>>(),
                Arg.Any<CancellationToken>()
            );
    }

    public static TheoryData<Exception> StorageErrors =>
        [
            new RequestFailedException("Storage unavailable"),
            new AggregateException(
                "Retry failed after 4 tries",
                new RequestFailedException("Connection refused")
            ),
        ];

    [Theory]
    [MemberData(nameof(StorageErrors))]
    public async Task A_storage_error_is_returned_as_a_failure(Exception storageError)
    {
        // Arrange
        _tableClient
            .QueryAsync<RegisteredUserEntity>(
                Arg.Any<string>(),
                Arg.Any<int?>(),
                Arg.Any<IEnumerable<string>>(),
                Arg.Any<CancellationToken>()
            )
            .Throws(storageError);

        // Act
        var result = await _client.GetRegisteredUser(
            EmailAddress,
            Laestab,
            Ukprn,
            _cancellationToken
        );

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.Failure);
    }

    private void TableHas(params RegisteredUserEntity[] rows)
    {
        var page = Page<RegisteredUserEntity>.FromValues(rows, null, Substitute.For<Response>());
        _tableClient
            .QueryAsync<RegisteredUserEntity>(
                Arg.Any<string>(),
                Arg.Any<int?>(),
                Arg.Any<IEnumerable<string>>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(AsyncPageable<RegisteredUserEntity>.FromPages([page]));
    }

    private static RegisteredUserEntity Row(string organisationKey, string guidanceVariant)
    {
        return new RegisteredUserEntity
        {
            PartitionKey = EmailAddress,
            RowKey = organisationKey,
            Email = EmailAddress,
            GuidanceVariant = guidanceVariant,
        };
    }
}
