using SchoolAccount.Application.Abstractions.Clients.Guidance;

namespace SchoolAccount.TestCommon.Builders.Abstractions.Clients.Guidance;

public class GuidanceContentBuilder
{
    private readonly List<GuidanceImportantDate> _importantDates = [];
    private readonly List<GuidanceUnderstandStatus> _understandStatuses = [];
    private readonly List<GuidanceStep> _steps = [];
    private readonly List<GuidanceLink> _links = [];
    private string _callToActionLabel = "Go to Autumn Census 2026";

    private Uri _callToActionUrl = new(
        "https://www.gov.uk/guidance/complete-the-school-census/generate-and-submit-your-return"
    );

    private string _caption = "Complete your census return";
    private string _overview;
    private string _supportServiceDescription =
        "Contact the Autumn school census team (opens in new tab)";
    private string _supportServiceTitle = "Get help with the Autumn school census";
    private Uri _supportServiceUrl = new("https://www.gov.uk/");
    private string _title = "Autumn School Census";

    public static GuidanceContentBuilder AGuidanceContent()
    {
        return new GuidanceContentBuilder();
    }

    public GuidanceContentBuilder WithTitle(string title)
    {
        _title = title;
        return this;
    }

    public GuidanceContentBuilder WithCaption(string caption)
    {
        _caption = caption;
        return this;
    }

    public GuidanceContentBuilder WithOverview(string overview)
    {
        _overview = overview;
        return this;
    }

    public GuidanceContentBuilder WithImportantDate(GuidanceImportantDateBuilder builder)
    {
        _importantDates.Add(builder.Build());
        return this;
    }

    public GuidanceContentBuilder WithImportantDates(params GuidanceImportantDateBuilder[] builders)
    {
        foreach (var builder in builders)
        {
            _importantDates.Add(builder.Build());
        }

        return this;
    }

    public GuidanceContentBuilder WithUnderstandStatus(GuidanceUnderstandStatusBuilder builder)
    {
        _understandStatuses.Add(builder.Build());
        return this;
    }

    public GuidanceContentBuilder WithUnderstandStatuses(
        params GuidanceUnderstandStatusBuilder[] builders
    )
    {
        foreach (var builder in builders)
        {
            _understandStatuses.Add(builder.Build());
        }

        return this;
    }

    public GuidanceContentBuilder WithSupportServiceTitle(string supportServiceTitle)
    {
        _supportServiceTitle = supportServiceTitle;
        return this;
    }

    public GuidanceContentBuilder WithSupportServiceDescription(string supportServiceDescription)
    {
        _supportServiceDescription = supportServiceDescription;
        return this;
    }

    public GuidanceContentBuilder WithSupportServiceUrl(Uri supportServiceUrl)
    {
        _supportServiceUrl = supportServiceUrl;
        return this;
    }

    public GuidanceContentBuilder WithSteps()
    {
        _steps.Add(
            new GuidanceStep
            {
                Order = 1,
                Key = "fake-step-1",
                Title = "This is a fake step 1",
                Body = "<p>This is a fake step body</p>",
            }
        );
        _steps.Add(
            new GuidanceStep
            {
                Order = 2,
                Key = "fake-step-2",
                Title = "This is a fake step 2",
                Body = "<p>This is a super fake step body</p>",
            }
        );

        return this;
    }

    public GuidanceContentBuilder WithLink(
        string title,
        string url,
        string description,
        DateOnly lastUpdated
    )
    {
        _links.Add(
            new GuidanceLink
            {
                Title = title,
                Url = new(url),
                Description = description,
                LastUpdated = lastUpdated,
            }
        );

        return this;
    }

    public GuidanceContentBuilder WithStep(string key, string title)
    {
        _steps.Add(
            new GuidanceStep
            {
                Order = _steps.Count + 1,
                Key = key,
                Title = title,
                Body = "<p>This is a fake step body</p>",
            }
        );

        return this;
    }

    public GuidanceContentBuilder WithCallToActionUrl(Uri callToActionUrl)
    {
        _callToActionUrl = callToActionUrl;
        return this;
    }

    public GuidanceContentBuilder WithCallToActionLabel(string callToActionButtonText)
    {
        _callToActionLabel = callToActionButtonText;
        return this;
    }

    public GuidanceContent Build()
    {
        return new GuidanceContent
        {
            Title = _title,
            Caption = _caption,
            Overview = _overview,
            ImportantDates = _importantDates,
            UnderstandStatuses = _understandStatuses,
            SupportService = new GuidanceSupportService
            {
                Title = _supportServiceTitle,
                Description = _supportServiceDescription,
                Url = _supportServiceUrl,
            },
            Steps = _steps,
            Links = _links,
            CallToAction = new GuidanceCallToAction
            {
                Label = _callToActionLabel,
                Url = _callToActionUrl,
            },
        };
    }
}
