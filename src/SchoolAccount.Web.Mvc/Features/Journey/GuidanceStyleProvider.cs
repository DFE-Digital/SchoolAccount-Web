using SchoolAccount.Application.Abstractions.Clients.RegisteredUsers;
using SchoolAccount.SharedKernel;
using static SchoolAccount.Web.Mvc.Features.Journey.GuidanceStyles;

namespace SchoolAccount.Web.Mvc.Features.Journey;

/// <summary>
/// Chooses the signed-in user's guidance style from their row in the RegisteredUsers table for
/// the organisation they signed in as. Anyone without a links row gets step-by-step.
/// </summary>
public class GuidanceStyleProvider(
    IUserContext userContext,
    IRegisteredUsersClient registeredUsersClient,
    ILogger<GuidanceStyleProvider> logger
)
{
    public async Task<string> GetGuidanceStyleAsync(CancellationToken cancellationToken)
    {
        if (userContext.Organisation is null || string.IsNullOrWhiteSpace(userContext.EmailAddress))
        {
            return StepByStep;
        }

        var result = await registeredUsersClient.GetRegisteredUser(
            userContext.Organisation,
            userContext.EmailAddress,
            cancellationToken
        );

        if (result.IsFailure)
        {
            if (result.Error.Type != ErrorType.NotFound)
            {
                logger.LogWarning(
                    "Could not read the registered user, so they get step-by-step guidance: {Error}",
                    result.Error.Description
                );
            }

            return StepByStep;
        }

        return result.Value.GuidanceVariant == Links ? Links : StepByStep;
    }
}
