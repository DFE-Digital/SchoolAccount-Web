using Microsoft.AspNetCore.Mvc;

namespace SchoolAccount.Web.Mvc.Infrastructure.Extensions;

public static class UrlHelperExtensions
{
    /// <summary>
    /// The page signed-in users land on, used wherever the service needs to send them "home".
    /// </summary>
    public static string HomePage(this IUrlHelper url)
    {
        return url.Action("DefaultJourney", "Journey")
            ?? throw new InvalidOperationException("The home page route cannot be resolved.");
    }

    /// <summary>
    /// Returns <paramref name="returnUrl"/> when it points to this site, otherwise the start page,
    /// so a crafted return URL can't send users to another site.
    /// </summary>
    public static Uri SafeReturnUrl(this IUrlHelper url, string? returnUrl)
    {
        return new Uri(url.IsLocalUrl(returnUrl) ? returnUrl : "/", UriKind.Relative);
    }
}
