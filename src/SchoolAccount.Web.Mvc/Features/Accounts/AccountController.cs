using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.FeatureManagement;
using SchoolAccount.SharedKernel;
using SchoolAccount.Web.Mvc.Authentication;
using SchoolAccount.Web.Mvc.Infrastructure;

namespace SchoolAccount.Web.Mvc.Features.Accounts;

[AllowAnonymous]
public class AccountController(
    IUserContext userContext,
    IFeatureManager featureManager,
    IAntiforgery antiforgery
) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Login(Uri? returnUrl = null)
    {
        var defaultRedirect = Url.Action("Journey", "Journey");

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

    /// <summary>
    /// The anti-forgery token is checked here rather than with the attribute so that a user who
    /// has already signed out in another tab is sent to the start page. Their token was issued
    /// for the signed-in user and would otherwise fail validation with a 400.
    /// </summary>
    [HttpPost]
    [IgnoreAntiforgeryToken]
    [SuppressMessage(
        "Security",
        "S4502:Make sure disabling CSRF protection is safe here",
        Justification = "The token is validated in the action once the user is known to be signed in."
    )]
    [SuppressMessage(
        "Security",
        "CA5391:Use antiforgery tokens in ASP.NET Core MVC controllers",
        Justification = "The token is validated in the action once the user is known to be signed in."
    )]
    public async Task<IActionResult> Logout()
    {
        if (!userContext.IsAuthenticated)
        {
            return RedirectToAction("Start", "Start");
        }

        if (!await antiforgery.IsRequestValidAsync(HttpContext))
        {
            return BadRequest();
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
