namespace SchoolAccount.TestCommon.Constants;

public static class UrlConstants
{
    public const string StartUrl = "/";
    public const string ErrorForbiddenUrl = "/Error/403";
    public const string ErrorNotFoundUrl = "/Error/404";
    public const string Error500Url = "/Error/500";
    public const string FeedbackUrl = "/Feedback";
    public const string FeedbackFooterThanksUrl = "#feedback-thanks";
    public const string FeedbackPageThanksUrl = "/Feedback#feedback-thanks";
    public const string FeedbackSubmissionUrl = "/Feedback/Submit";
    public const string JourneyActionId = "SchoolCensus2026_Autumn";
    public const string JourneyUrl = $"/Journey/{JourneyActionId}";
    public const string DefaultJourneyUrl = "/Journey";
    public const string JourneyInitialCensusUrl = "/Journey?census=1";
    public const string JourneyReturnUrl = "/?ReturnUrl=%2FJourney%2FSchoolCensus2026_Autumn";
    public const string LoggedOutUrl = "/Account/LoggedOut";
    public const string LoginUrl = "/Account/Login";
    public const string LoginWithExternalReturnUrl =
        "/Account/Login?returnUrl=https%3A%2F%2Fwww.google.com";
    public const string LoginWithJourneyReturnUrl =
        "/Account/Login?returnUrl=%2FJourney%2FSchoolCensus2026_Autumn";
    public const string LogoutUrl = "/Account/Logout";
    public const string OidcAuthorityUrl = $"https://idp.example.com";
    public const string OidcSignInUrl = "/signin-oidc";
    public const string SubmitRedirectUrl = "/Submit";
}
