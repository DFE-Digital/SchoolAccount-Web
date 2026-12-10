using Microsoft.AspNetCore.Antiforgery;

namespace SchoolAccount.IntegrationTests.Common.Fakes;

public class RejectingAntiforgery : IAntiforgery
{
    private static readonly AntiforgeryTokenSet _tokens = new(
        "test-token",
        "test-token",
        "__RequestVerificationToken",
        "RequestVerificationToken"
    );

    public AntiforgeryTokenSet GetAndStoreTokens(HttpContext httpContext)
    {
        return _tokens;
    }

    public AntiforgeryTokenSet GetTokens(HttpContext httpContext)
    {
        return _tokens;
    }

    public Task<bool> IsRequestValidAsync(HttpContext httpContext)
    {
        return Task.FromResult(false);
    }

    public Task ValidateRequestAsync(HttpContext httpContext)
    {
        throw new AntiforgeryValidationException("The antiforgery token was rejected.");
    }

    public void SetCookieTokenAndHeader(HttpContext httpContext) { }
}
