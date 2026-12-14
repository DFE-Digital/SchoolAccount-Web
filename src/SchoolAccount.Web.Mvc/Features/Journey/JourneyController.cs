using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.FeatureManagement;
using SchoolAccount.Application.Abstractions.Messaging;
using SchoolAccount.Application.Features.Collect.Actions.GetAction;
using SchoolAccount.SharedKernel;
using SchoolAccount.Web.Mvc.Infrastructure;

namespace SchoolAccount.Web.Mvc.Features.Journey;

[Route("/{action}")]
[Authorize]
public class JourneyController(
    IUserContext userContext,
    IQueryHandler<GetActionQuery, GetActionResponse> getActionHandler,
    IFeatureManager featureManager,
    TimeProvider timeProvider
) : Controller
{
    // Hardcoded until the journey is reached from a list of actions
    public const string DefaultActionId = "SchoolCensus2026_Autumn";

    // Keeps links, bookmarks and sign-in return URLs to /Journey working
    [HttpGet("/Journey")]
    public IActionResult DefaultJourney()
    {
        return RedirectToAction(nameof(Journey), new { actionId = DefaultActionId });
    }

    // Action IDs are letters, digits, hyphens and underscores, so anything else is not found.
    // \z rather than $, which would also allow a trailing line break
    [HttpGet(@"{actionId:regex(^[[A-Za-z0-9_-]]+\z)}")]
    public async Task<IActionResult> Journey(string actionId, CancellationToken cancellationToken)
    {
        var isCensusClosed = await featureManager.IsEnabledAsync(FeatureFlags.CensusClosure);

        var query = new GetActionQuery
        {
            ActionId = actionId,
            Id = userContext.Id!,
            EmailAddress = userContext.EmailAddress!,
            Organisation = userContext.Organisation!,
        };

        var actionResult = await getActionHandler.Handle(query, cancellationToken);

        if (actionResult.IsFailure)
        {
            if (actionResult.Error.Type == ErrorType.NotFound)
            {
                return NotFound();
            }

            throw new InvalidOperationException(
                $"Action {actionId} could not be loaded: {actionResult.Error.Code}"
            );
        }

        var builder = new JourneyViewModelBuilder(timeProvider);
        var journeyViewModel = builder.Build(
            userContext.Name,
            actionResult.Value,
            userContext.Organisation!,
            isCensusClosed
        );

        return View(journeyViewModel);
    }
}
