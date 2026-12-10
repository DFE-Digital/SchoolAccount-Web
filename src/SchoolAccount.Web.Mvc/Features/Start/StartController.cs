using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolAccount.SharedKernel;

namespace SchoolAccount.Web.Mvc.Features.Start;

[Route("/")]
public class StartController(IUserContext userContext) : Controller
{
    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> Start()
    {
        if (userContext.IsAuthenticated)
        {
            return RedirectToAction("Journey", "Journey");
        }

        return View(new StartViewModel());
    }
}
