using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Routing;
using SchoolAccount.TestCommon.Constants;
using SchoolAccount.Web.Mvc.Infrastructure.Extensions;
using Shouldly;

namespace SchoolAccount.Web.Mvc.UnitTests.Infrastructure.Extensions;

public class UrlHelperExtensionsTests
{
    private readonly UrlHelper _url = new(
        new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor())
    );

    [Fact]
    public void A_local_return_url_is_kept()
    {
        // Arrange & Act
        var safeReturnUrl = _url.SafeReturnUrl(UrlConstants.JourneyInitialCensusUrl);

        // Assert
        safeReturnUrl.IsAbsoluteUri.ShouldBeFalse();
        safeReturnUrl.OriginalString.ShouldBe(UrlConstants.JourneyInitialCensusUrl);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("https://www.example.com/")]
    [InlineData("//www.example.com/")]
    [InlineData("/\\www.example.com/")]
    public void A_missing_or_external_return_url_becomes_the_home_page(string? returnUrl)
    {
        // Arrange & Act
        var safeReturnUrl = _url.SafeReturnUrl(returnUrl);

        // Assert
        safeReturnUrl.OriginalString.ShouldBe(UrlConstants.StartUrl);
    }
}
