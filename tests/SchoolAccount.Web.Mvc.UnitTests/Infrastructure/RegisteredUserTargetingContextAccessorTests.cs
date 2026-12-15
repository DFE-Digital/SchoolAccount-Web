using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using NSubstitute;
using SchoolAccount.Application.Abstractions.Clients.RegisteredUsers;
using SchoolAccount.SharedKernel;
using SchoolAccount.SharedKernel.Authentication;
using SchoolAccount.Web.Mvc.Infrastructure;
using Shouldly;

namespace SchoolAccount.Web.Mvc.UnitTests.Infrastructure;

public class RegisteredUserTargetingContextAccessorTests
{
    private const string UserId = "EEEEEEEE-EEEE-EEEE-EEEE-EEEEEEEEEEEE";
    private const string EmailAddress = "jo.bloggs@example.com";
    private const string SchoolUkprn = "10012345";
    private const string TrustUkprn = "10067890";

    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IRegisteredUsersClient _registeredUsersClient =
        Substitute.For<IRegisteredUsersClient>();
    private readonly FakeLogger<RegisteredUserTargetingContextAccessor> _logger = new();
    private readonly HttpContextAccessor _httpContextAccessor = new();

    public RegisteredUserTargetingContextAccessorTests()
    {
        _httpContextAccessor.HttpContext = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection()
                .AddSingleton(_userContext)
                .AddSingleton(_registeredUsersClient)
                .BuildServiceProvider(),
        };
    }

    [Fact]
    public async Task A_registered_user_is_put_in_the_group_for_their_guidance_variant()
    {
        // Arrange
        SignIn(School(laCode: "881", establishmentNumber: "2950"));
        RegisterUser("8812950", "links");
        var accessor = CreateAccessor();

        // Act
        var targetingContext = await accessor.GetContextAsync();

        // Assert
        targetingContext.UserId.ShouldBe(UserId);
        targetingContext.Groups.ShouldBe(["GuidanceVariant:links"]);
    }

    [Fact]
    public async Task The_la_code_and_establishment_number_are_padded_to_make_the_laestab()
    {
        // Arrange
        SignIn(School(laCode: "1", establishmentNumber: "12"));
        RegisterUser("0010012", "step-by-step");
        var accessor = CreateAccessor();

        // Act
        var targetingContext = await accessor.GetContextAsync();

        // Assert
        targetingContext.Groups.ShouldBe(["GuidanceVariant:step-by-step"]);
    }

    [Fact]
    public async Task A_user_not_registered_at_the_school_is_in_no_groups()
    {
        // Arrange
        SignIn(School(laCode: "881", establishmentNumber: "2950"));
        _registeredUsersClient
            .GetRegisteredUser(EmailAddress, "8812950", SchoolUkprn, Arg.Any<CancellationToken>())
            .Returns(
                Result.Failure<RegisteredUser>(
                    Error.NotFound("RegisteredUsers.NotFound", "Not registered")
                )
            );
        var accessor = CreateAccessor();

        // Act
        var targetingContext = await accessor.GetContextAsync();

        // Assert
        targetingContext.UserId.ShouldBe(UserId);
        targetingContext.Groups.ShouldBeEmpty();
        _logger.Collector.Count.ShouldBe(0);
    }

    [Fact]
    public async Task A_user_whose_row_cannot_be_read_is_in_no_groups_and_a_warning_is_logged()
    {
        // Arrange
        SignIn(School(laCode: "881", establishmentNumber: "2950"));
        _registeredUsersClient
            .GetRegisteredUser(EmailAddress, "8812950", SchoolUkprn, Arg.Any<CancellationToken>())
            .Returns(
                Result.Failure<RegisteredUser>(
                    Error.Failure("RegisteredUsers.Unavailable", "Storage unavailable")
                )
            );
        var accessor = CreateAccessor();

        // Act
        var targetingContext = await accessor.GetContextAsync();

        // Assert
        targetingContext.UserId.ShouldBe(UserId);
        targetingContext.Groups.ShouldBeEmpty();
        _logger.LatestRecord.Level.ShouldBe(LogLevel.Warning);
    }

    [Fact]
    public async Task A_trust_user_is_looked_up_by_their_trusts_ukprn()
    {
        // Arrange
        SignIn(Trust(TrustUkprn));
        _registeredUsersClient
            .GetRegisteredUser(EmailAddress, null, TrustUkprn, Arg.Any<CancellationToken>())
            .Returns(
                new RegisteredUser
                {
                    EmailAddress = EmailAddress,
                    OrganisationKey = TrustUkprn,
                    GuidanceVariant = "links",
                }
            );
        var accessor = CreateAccessor();

        // Act
        var targetingContext = await accessor.GetContextAsync();

        // Assert
        targetingContext.UserId.ShouldBe(UserId);
        targetingContext.Groups.ShouldBe(["GuidanceVariant:links"]);
    }

    [Fact]
    public async Task An_organisation_with_no_laestab_or_ukprn_is_not_looked_up()
    {
        // Arrange
        SignIn(Trust(ukprn: null));
        var accessor = CreateAccessor();

        // Act
        var targetingContext = await accessor.GetContextAsync();

        // Assert
        targetingContext.UserId.ShouldBe(UserId);
        targetingContext.Groups.ShouldBeEmpty();
        await _registeredUsersClient
            .DidNotReceive()
            .GetRegisteredUser(
                Arg.Any<string>(),
                Arg.Any<string?>(),
                Arg.Any<string?>(),
                Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public async Task A_signed_out_user_has_no_targeting_details()
    {
        // Arrange
        _userContext.IsAuthenticated.Returns(false);
        var accessor = CreateAccessor();

        // Act
        var targetingContext = await accessor.GetContextAsync();

        // Assert
        targetingContext.UserId.ShouldBeNull();
        targetingContext.Groups.ShouldBeEmpty();
        await _registeredUsersClient
            .DidNotReceive()
            .GetRegisteredUser(
                Arg.Any<string>(),
                Arg.Any<string?>(),
                Arg.Any<string?>(),
                Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public async Task The_table_is_read_once_per_request()
    {
        // Arrange
        SignIn(School(laCode: "881", establishmentNumber: "2950"));
        RegisterUser("8812950", "links");
        var accessor = CreateAccessor();

        // Act
        await accessor.GetContextAsync();
        var targetingContext = await accessor.GetContextAsync();

        // Assert
        targetingContext.Groups.ShouldBe(["GuidanceVariant:links"]);
        await _registeredUsersClient
            .Received(1)
            .GetRegisteredUser(EmailAddress, "8812950", SchoolUkprn, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Outside_a_request_there_are_no_targeting_details()
    {
        // Arrange
        var accessor = new RegisteredUserTargetingContextAccessor(
            new HttpContextAccessor(),
            _logger
        );

        // Act
        var targetingContext = await accessor.GetContextAsync();

        // Assert
        targetingContext.UserId.ShouldBeNull();
        targetingContext.Groups.ShouldBeEmpty();
    }

    private RegisteredUserTargetingContextAccessor CreateAccessor()
    {
        return new RegisteredUserTargetingContextAccessor(_httpContextAccessor, _logger);
    }

    private void SignIn(Organisation organisation)
    {
        _userContext.IsAuthenticated.Returns(true);
        _userContext.Id.Returns(UserId);
        _userContext.EmailAddress.Returns(EmailAddress);
        _userContext.Organisation.Returns(organisation);
    }

    private void RegisterUser(string laestab, string guidanceVariant)
    {
        _registeredUsersClient
            .GetRegisteredUser(EmailAddress, laestab, SchoolUkprn, Arg.Any<CancellationToken>())
            .Returns(
                new RegisteredUser
                {
                    EmailAddress = EmailAddress,
                    OrganisationKey = laestab,
                    GuidanceVariant = guidanceVariant,
                }
            );
    }

    private static Organisation School(string laCode, string establishmentNumber)
    {
        return new Organisation
        {
            Id = "school-id",
            Name = "A school",
            Category = new Category
            {
                Id = Organisation.EstablishmentCategoryId,
                Name = "Establishment",
            },
            LocalAuthority = new LocalAuthority
            {
                Id = "la-id",
                Name = "A local authority",
                Code = laCode,
            },
            EstablishmentNumber = establishmentNumber,
            Ukprn = SchoolUkprn,
        };
    }

    private static Organisation Trust(string? ukprn)
    {
        return new Organisation
        {
            Id = "trust-id",
            Name = "A trust",
            Category = new Category
            {
                Id = Organisation.MultiAcademyTrustCategoryId,
                Name = "Multi-Academy Trust",
            },
            Ukprn = ukprn,
        };
    }
}
