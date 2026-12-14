using SchoolAccount.Infrastructure.Clients.Collect.Actions.GetActionStatuses;
using SchoolAccount.SharedKernel.Authentication;
using Shouldly;

namespace SchoolAccount.Infrastructure.UnitTests.Clients.Collect.Actions.GetActionStatuses;

public class GetActionStatusesMapperTests
{
    private const string _actionId = "SchoolCensus2026_Autumn";

    private static readonly List<Organisation> _organisations =
    [
        new() { Id = "first-org-id", Name = "First School" },
        new() { Id = "second-org-id", Name = "Second School" },
    ];

    [Fact]
    public void An_organisations_status_is_mapped_to_an_action_status()
    {
        // Arrange
        var octoberThird2026 = new DateTime(2026, 10, 03, 2, 0, 0, DateTimeKind.Utc);
        var status = new OrganisationStatusApiResponse
        {
            OrganisationId = "second-org-id",
            Status = "Loaded_and_Validated",
            Errors = 1,
            Queries = 2,
            UpdatedAt = octoberThird2026,
        };

        // Act
        var actionStatus = GetActionStatusesMapper.ToResponse(status, _actionId, _organisations);

        // Assert
        actionStatus.ShouldSatisfyAllConditions(
            response => response.Id.ShouldBe("second-org-id"),
            response => response.SchoolName.ShouldBe("Second School"),
            response => response.Interesting.ShouldBeTrue(),
            response => response.Actions.ShouldHaveSingleItem().Name.ShouldBe(_actionId),
            response => response.Actions[0].Status.Name.ShouldBe("Loaded_and_Validated"),
            response => response.Actions[0].Errors.ShouldBe(1),
            response => response.Actions[0].Queries.ShouldBe(2),
            response => response.Actions[0].UpdatedAt.ShouldBe(octoberThird2026)
        );
    }

    [Fact]
    public void An_unavailable_status_is_mapped_without_errors_queries_or_an_update_time()
    {
        // Arrange
        var status = new OrganisationStatusApiResponse
        {
            OrganisationId = "first-org-id",
            Status = "Unavailable",
        };

        // Act
        var actionStatus = GetActionStatusesMapper.ToResponse(status, _actionId, _organisations);

        // Assert
        var action = actionStatus.Actions.ShouldHaveSingleItem();
        action.ShouldSatisfyAllConditions(
            mapped => mapped.Status.Name.ShouldBe("Unavailable"),
            mapped => mapped.Errors.ShouldBeNull(),
            mapped => mapped.Queries.ShouldBeNull(),
            mapped => mapped.UpdatedAt.ShouldBeNull()
        );
    }

    [Fact]
    public void A_not_applicable_status_is_not_interesting_and_has_no_actions()
    {
        // Arrange
        var status = new OrganisationStatusApiResponse
        {
            OrganisationId = "first-org-id",
            Status = GetActionStatusesMapper.NotApplicableStatus,
        };

        // Act
        var actionStatus = GetActionStatusesMapper.ToResponse(status, _actionId, _organisations);

        // Assert
        actionStatus.Interesting.ShouldBeFalse();
        actionStatus.Actions.ShouldBeEmpty();
    }

    [Fact]
    public void A_status_for_an_unknown_organisation_is_mapped_with_no_school_name()
    {
        // Arrange
        var status = new OrganisationStatusApiResponse
        {
            OrganisationId = "unknown-org-id",
            Status = "Submitted",
        };

        // Act
        var actionStatus = GetActionStatusesMapper.ToResponse(status, _actionId, _organisations);

        // Assert
        actionStatus.SchoolName.ShouldBeEmpty();
    }

    [Fact]
    public void A_lookup_is_mapped_to_an_api_request()
    {
        // Arrange & Act
        var request = GetActionStatusesMapper.ToApiRequest(
            "test-user-id",
            "test-user@example.com",
            _organisations
        );

        // Assert
        request.ShouldSatisfyAllConditions(
            r => r.Id.ShouldBe("test-user-id"),
            r => r.Email.ShouldBe("test-user@example.com"),
            r => r.Organisations.ShouldBe(_organisations)
        );
    }
}
