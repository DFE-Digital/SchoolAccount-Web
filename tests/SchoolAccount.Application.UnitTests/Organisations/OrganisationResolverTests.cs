using NSubstitute;
using SchoolAccount.Application.Abstractions.Clients.Academies;
using SchoolAccount.Application.Organisations;
using SchoolAccount.SharedKernel;
using SchoolAccount.SharedKernel.Authentication;
using Shouldly;
using static SchoolAccount.Application.UnitTests.Common.Builders.Abstractions.Clients.Academies.GetAcademyEstablishmentResponseBuilder;
using static SchoolAccount.Application.UnitTests.Common.Builders.Abstractions.Clients.Academies.GetAcademyTrustResponseBuilder;
using static SchoolAccount.SharedKernel.Authentication.Organisation;

namespace SchoolAccount.Application.UnitTests.Organisations;

public class OrganisationResolverTests
{
    private const string _trustUkprn = "1234567";

    private static readonly Organisation _school = new()
    {
        Id = "test-school-id",
        Name = "Test School",
        Category = new Category { Id = EstablishmentCategoryId, Name = "Establishment" },
    };

    private static readonly Organisation _trust = new()
    {
        Id = "test-trust-id",
        Name = "Test Trust",
        Ukprn = _trustUkprn,
        Category = new Category { Id = MultiAcademyTrustCategoryId, Name = "Multi Academy Trust" },
    };

    private readonly CancellationToken _cancellationToken = TestContext.Current.CancellationToken;
    private readonly IAcademiesApiClient _academiesClient = Substitute.For<IAcademiesApiClient>();

    [Fact]
    public async Task A_school_is_its_own_organisation()
    {
        // Act
        var organisations = await CreateResolver().GetOrganisations(_school, _cancellationToken);

        // Assert
        organisations.ShouldHaveSingleItem().ShouldBe(_school);
        await _academiesClient
            .DidNotReceive()
            .GetTrustDetails(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task A_trust_without_a_ukprn_is_its_own_organisation()
    {
        // Arrange
        var trust = _trust with { Ukprn = null };

        // Act
        var organisations = await CreateResolver().GetOrganisations(trust, _cancellationToken);

        // Assert
        organisations.ShouldHaveSingleItem().ShouldBe(trust);
        await _academiesClient
            .DidNotReceive()
            .GetTrustDetails(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task A_trusts_establishments_are_its_organisations()
    {
        // Arrange
        TrustReturns(
            Result.Success(
                AnAcademyTrust()
                    .WithEstablishments(
                        AnAcademyEstablishment().WithName("First Establishment"),
                        AnAcademyEstablishment().WithName("Second Establishment")
                    )
                    .Build()
            )
        );

        // Act
        var organisations = await CreateResolver().GetOrganisations(_trust, _cancellationToken);

        // Assert
        organisations
            .Select(organisation => organisation.Name)
            .ShouldBe(["First Establishment", "Second Establishment"]);
    }

    [Fact]
    public async Task A_trust_without_establishments_is_its_own_organisation()
    {
        // Arrange
        TrustReturns(Result.Success(AnAcademyTrust().Build()));

        // Act
        var organisations = await CreateResolver().GetOrganisations(_trust, _cancellationToken);

        // Assert
        organisations.ShouldHaveSingleItem().ShouldBe(_trust);
    }

    [Fact]
    public async Task A_trust_is_its_own_organisation_when_the_academies_api_fails()
    {
        // Arrange
        TrustReturns(
            Result.Failure<GetAcademyTrustResponse>(
                Error.Failure("Academies.Failed", "The trust could not be fetched")
            )
        );

        // Act
        var organisations = await CreateResolver().GetOrganisations(_trust, _cancellationToken);

        // Assert
        organisations.ShouldHaveSingleItem().ShouldBe(_trust);
    }

    private OrganisationResolver CreateResolver()
    {
        return new OrganisationResolver(_academiesClient);
    }

    private void TrustReturns(Result<GetAcademyTrustResponse> trust)
    {
        _academiesClient.GetTrustDetails(_trustUkprn, _cancellationToken).Returns(trust);
    }
}
