using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolAccount.Web.Mvc.Infrastructure.Extensions;

namespace SchoolAccount.Web.Mvc.Features.Start;

[Route("/")]
public class StartController(
    IAuthorizationService authorizationService,
    IAuthorizationPolicyProvider policyProvider
) : Controller
{
    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> Start()
    {
        // Only send users on when the journey page will let them in. Anyone it would refuse,
        // such as a user with no organisation, would otherwise bounce between it and the error page.
        var journeyPolicy = await policyProvider.GetDefaultPolicyAsync();
        var authorization = await authorizationService.AuthorizeAsync(User, journeyPolicy);

        if (authorization.Succeeded)
        {
            return LocalRedirect(Url.HomePage());
        }

        return View(new StartViewModel());
    }
}
