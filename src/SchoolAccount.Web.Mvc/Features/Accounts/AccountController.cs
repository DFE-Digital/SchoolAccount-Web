using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.FeatureManagement;
using SchoolAccount.SharedKernel;
using SchoolAccount.Web.Mvc.Authentication;
using SchoolAccount.Web.Mvc.Features.Journey;
using SchoolAccount.Web.Mvc.Infrastructure;

namespace SchoolAccount.Web.Mvc.Features.Accounts;

[AllowAnonymous]
public class AccountController(
    IUserContext userContext,
    IFeatureManager featureManager,
    IOptions<CensusSettings> censusSettings
) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Login(Uri? returnUrl = null)
    {
        var defaultRedirect = Url.Action(
            "Journey",
            "Journey",
            new { actionId = censusSettings.Value.CurrentOpenCensus }
        );

        if (defaultRedirect is null)
        {
            var message = "A return url cannot be automatically determined";
            throw new ArgumentException(message, nameof(returnUrl));
        }

        returnUrl ??= new Uri(defaultRedirect, UriKind.Relative);

        if (!Url.IsLocalUrl(returnUrl.ToString()))
        {
            return ValidationProblem();
        }

        return Challenge(
            new AuthenticationProperties { RedirectUri = returnUrl.ToString() },
            await GetDsiSchemeAsync()
        );
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        if (!userContext.IsAuthenticated)
        {
            return RedirectToAction("Start", "Start");
        }

        HttpContext.Session.Clear();

        return base.SignOut(
            await GetDsiSchemeAsync(),
            CookieAuthenticationDefaults.AuthenticationScheme
        );
    }

    [HttpGet]
    public IActionResult LoggedOut()
    {
        HttpContext.Session.Clear();

        return RedirectToAction("Start", "Start");
    }

    private async Task<string> GetDsiSchemeAsync()
    {
        return await featureManager.IsEnabledAsync(FeatureFlags.DsiAuthorizationCodeFlow)
            ? DsiAuthenticationSchemes.CodeFlow
            : DsiAuthenticationSchemes.IdTokenFlow;
    }
}
