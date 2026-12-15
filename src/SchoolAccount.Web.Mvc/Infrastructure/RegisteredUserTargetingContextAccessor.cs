using Microsoft.FeatureManagement.FeatureFilters;
using SchoolAccount.Application.Abstractions.Clients.RegisteredUsers;
using SchoolAccount.SharedKernel;

namespace SchoolAccount.Web.Mvc.Infrastructure;

/// <summary>
/// Tells feature management who the signed-in user is, and puts them in groups taken from
/// their row in the RegisteredUsers table for the organisation they signed in as, found by its
/// LAESTAB or UKPRN. Variant feature flags allocate variants to these groups.
/// </summary>
/// <remarks>
/// Feature management holds this as a singleton, so the request's services are resolved from
/// the HttpContext. The table is read once per request.
/// </remarks>
public sealed class RegisteredUserTargetingContextAccessor(
    IHttpContextAccessor httpContextAccessor,
    ILogger<RegisteredUserTargetingContextAccessor> logger
) : ITargetingContextAccessor
{
    public const string GuidanceVariantGroupPrefix = "GuidanceVariant:";

    private static readonly object _cacheKey = new();

    public async ValueTask<TargetingContext> GetContextAsync()
    {
        var httpContext = httpContextAccessor.HttpContext;

        if (httpContext is null)
        {
            return new TargetingContext { Groups = [] };
        }

        if (
            httpContext.Items.TryGetValue(_cacheKey, out var cached)
            && cached is TargetingContext cachedContext
        )
        {
            return cachedContext;
        }

        var targetingContext = await BuildContextAsync(httpContext);
        httpContext.Items[_cacheKey] = targetingContext;

        return targetingContext;
    }

    private async Task<TargetingContext> BuildContextAsync(HttpContext httpContext)
    {
        var userContext = httpContext.RequestServices.GetRequiredService<IUserContext>();

        if (!userContext.IsAuthenticated)
        {
            return new TargetingContext { Groups = [] };
        }

        var emailAddress = userContext.EmailAddress;
        var laestab = userContext.Organisation?.Laestab;
        var ukprn = string.IsNullOrWhiteSpace(userContext.Organisation?.Ukprn)
            ? null
            : userContext.Organisation.Ukprn;

        if (string.IsNullOrWhiteSpace(emailAddress) || laestab is null && ukprn is null)
        {
            return new TargetingContext { UserId = userContext.Id, Groups = [] };
        }

        var registeredUsersClient =
            httpContext.RequestServices.GetRequiredService<IRegisteredUsersClient>();
        var result = await registeredUsersClient.GetRegisteredUser(
            emailAddress,
            laestab,
            ukprn,
            httpContext.RequestAborted
        );

        if (result.IsFailure)
        {
            if (result.Error.Type != ErrorType.NotFound)
            {
                logger.LogWarning(
                    "Could not read the registered user, so they get the default variants: {Error}",
                    result.Error.Description
                );
            }

            return new TargetingContext { UserId = userContext.Id, Groups = [] };
        }

        var groups = string.IsNullOrWhiteSpace(result.Value.GuidanceVariant)
            ? []
            : new[] { GuidanceVariantGroupPrefix + result.Value.GuidanceVariant };

        return new TargetingContext { UserId = userContext.Id, Groups = groups };
    }
}
