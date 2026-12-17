using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using NSubstitute;
using SchoolAccount.Application.Abstractions.Clients.RegisteredUsers;
using SchoolAccount.SharedKernel;
using SchoolAccount.SharedKernel.Authentication;
using SchoolAccount.Web.Mvc.Features.Journey;
using Shouldly;

namespace SchoolAccount.Web.Mvc.UnitTests.Features.Journey;

public class GuidanceStyleProviderTests
{
    private const string EmailAddress = "jo.bloggs@example.com";

    private static readonly Organisation _organisation = new()
    {
        Id = "trust-id",
        Name = "A trust",
        Category = new Category
        {
            Id = Organisation.MultiAcademyTrustCategoryId,
            Name = "Multi-Academy Trust",
        },
        Ukprn = "10067890",
    };

    private readonly CancellationToken _cancellationToken = TestContext.Current.CancellationToken;
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IRegisteredUsersClient _registeredUsersClient =
        Substitute.For<IRegisteredUsersClient>();
    private readonly FakeLogger<GuidanceStyleProvider> _logger = new();
    private readonly GuidanceStyleProvider _provider;

    public GuidanceStyleProviderTests()
    {
        _provider = new GuidanceStyleProvider(_userContext, _registeredUsersClient, _logger);
    }

    [Theory]
    [InlineData(GuidanceStyles.StepByStep)]
    [InlineData(GuidanceStyles.Links)]
    public async Task A_registered_user_gets_their_guidance_variant(string guidanceVariant)
    {
        // Arrange
        SignIn(_organisation);
        UserIsRegistered(guidanceVariant);

        // Act
        var guidanceStyle = await _provider.GetGuidanceStyleAsync(_cancellationToken);

        // Assert
        guidanceStyle.ShouldBe(guidanceVariant);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("something-else")]
    public async Task A_registered_user_without_a_known_variant_gets_step_by_step(
        string? guidanceVariant
    )
    {
        // Arrange
        SignIn(_organisation);
        UserIsRegistered(guidanceVariant);

        // Act
        var guidanceStyle = await _provider.GetGuidanceStyleAsync(_cancellationToken);

        // Assert
        guidanceStyle.ShouldBe(GuidanceStyles.StepByStep);
    }

    [Fact]
    public async Task A_user_not_registered_at_the_organisation_gets_step_by_step()
    {
        // Arrange
        SignIn(_organisation);
        LookupFails(SharedKernel.Error.NotFound("RegisteredUsers.NotFound", "Not registered"));

        // Act
        var guidanceStyle = await _provider.GetGuidanceStyleAsync(_cancellationToken);

        // Assert
        guidanceStyle.ShouldBe(GuidanceStyles.StepByStep);
        _logger.Collector.Count.ShouldBe(0);
    }

    [Fact]
    public async Task A_user_whose_row_cannot_be_read_gets_step_by_step_and_a_warning_is_logged()
    {
        // Arrange
        SignIn(_organisation);
        LookupFails(
            SharedKernel.Error.Failure("RegisteredUsers.Unavailable", "Storage unavailable")
        );

        // Act
        var guidanceStyle = await _provider.GetGuidanceStyleAsync(_cancellationToken);

        // Assert
        guidanceStyle.ShouldBe(GuidanceStyles.StepByStep);
        _logger.LatestRecord.Level.ShouldBe(LogLevel.Warning);
    }

    [Fact]
    public async Task A_user_with_no_organisation_gets_step_by_step_without_a_lookup()
    {
        // Arrange
        SignIn(organisation: null);

        // Act
        var guidanceStyle = await _provider.GetGuidanceStyleAsync(_cancellationToken);

        // Assert
        guidanceStyle.ShouldBe(GuidanceStyles.StepByStep);
        await _registeredUsersClient
            .DidNotReceive()
            .GetRegisteredUser(
                Arg.Any<Organisation>(),
                Arg.Any<string>(),
                Arg.Any<CancellationToken>()
            );
    }

    private void SignIn(Organisation? organisation)
    {
        _userContext.EmailAddress.Returns(EmailAddress);
        _userContext.Organisation.Returns(organisation);
    }

    private void UserIsRegistered(string? guidanceVariant)
    {
        _registeredUsersClient
            .GetRegisteredUser(_organisation, EmailAddress, Arg.Any<CancellationToken>())
            .Returns(
                new RegisteredUser
                {
                    EmailAddress = EmailAddress,
                    OrganisationKey = "10067890",
                    GuidanceVariant = guidanceVariant,
                }
            );
    }

    private void LookupFails(SharedKernel.Error error)
    {
        _registeredUsersClient
            .GetRegisteredUser(_organisation, EmailAddress, Arg.Any<CancellationToken>())
            .Returns(Result.Failure<RegisteredUser>(error));
    }
}
