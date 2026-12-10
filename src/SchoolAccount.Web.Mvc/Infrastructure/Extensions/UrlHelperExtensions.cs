using Microsoft.AspNetCore.Mvc;

namespace SchoolAccount.Web.Mvc.Infrastructure.Extensions;

public static class UrlHelperExtensions
{
    /// <summary>
    /// Returns <paramref name="returnUrl"/> when it points to this site, otherwise the start page,
    /// so a crafted return URL can't send users to another site.
    /// </summary>
    public static Uri SafeReturnUrl(this IUrlHelper url, string? returnUrl)
    {
        return new Uri(url.IsLocalUrl(returnUrl) ? returnUrl : "/", UriKind.Relative);
    }
}
