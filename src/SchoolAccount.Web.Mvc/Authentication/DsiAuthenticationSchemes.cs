using Microsoft.AspNetCore.Authentication.OpenIdConnect;

namespace SchoolAccount.Web.Mvc.Authentication;

/// <summary>
/// DfE Sign-in has a client for each flow. Both schemes share the callback path, and each skips
/// responses whose state it can't read, so the scheme that started the sign-in handles it.
/// </summary>
public static class DsiAuthenticationSchemes
{
    public const string CodeFlow = OpenIdConnectDefaults.AuthenticationScheme;
    public const string IdTokenFlow = "OpenIdConnectIdToken";
}
