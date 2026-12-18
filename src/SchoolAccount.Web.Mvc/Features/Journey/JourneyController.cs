using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.FeatureManagement;
using SchoolAccount.Application.Abstractions.Messaging;
using SchoolAccount.Application.Features.Actions.GetAction;
using SchoolAccount.SharedKernel;
using SchoolAccount.Web.Mvc.Infrastructure;

namespace SchoolAccount.Web.Mvc.Features.Journey;

[Route("/{action}")]
[Authorize]
public class JourneyController(
    IUserContext userContext,
    IQueryHandler<GetActionQuery, GetActionResponse> getActionHandler,
    IFeatureManager featureManager,
    TimeProvider timeProvider,
    GuidanceStyleProvider guidanceStyleProvider,
    IOptions<CensusSettings> censusSettings
) : Controller
{
    [HttpGet("/Journey")]
    public async Task<IActionResult> DefaultJourney(CancellationToken cancellationToken)
    {
        var actionId = censusSettings.Value.CurrentOpenCensus;

        return await ShowJourneyAsync(actionId, cancellationToken);
    }

    [HttpGet(@"{actionId:regex(^[[A-Za-z0-9_-]]+\z)}")]
    public async Task<IActionResult> Journey(string actionId, CancellationToken cancellationToken)
    {
        return await ShowJourneyAsync(actionId, cancellationToken);
    }

    private async Task<IActionResult> ShowJourneyAsync(
        string actionId,
        CancellationToken cancellationToken
    )
    {
        var isCensusClosed = await featureManager.IsEnabledAsync(FeatureFlags.CensusClosure);
        var organisation = userContext.Organisation!;

        var query = new GetActionQuery
        {
            ActionId = actionId,
            Id = userContext.Id!,
            EmailAddress = userContext.EmailAddress!,
            Organisation = organisation,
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

        var guidanceStyle = await guidanceStyleProvider.GetGuidanceStyleAsync(cancellationToken);

        if (organisation.IsEstablishment)
        {
            var builder = new SingleSchoolJourneyViewModelBuilder(timeProvider);
            var viewModel = builder.Build(
                actionResult.Value,
                organisation,
                isCensusClosed,
                guidanceStyle
            );

            return View("SingleSchoolJourney", viewModel);
        }
        else
        {
            var builder = new MultipleSchoolsJourneyViewModelBuilder(timeProvider);
            var viewModel = builder.Build(
                actionResult.Value,
                organisation,
                isCensusClosed,
                guidanceStyle
            );

            return View("MultipleSchoolsJourney", viewModel);
        }
    }
}
