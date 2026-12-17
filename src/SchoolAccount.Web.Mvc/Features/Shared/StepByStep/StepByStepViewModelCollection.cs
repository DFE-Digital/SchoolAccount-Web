using SchoolAccount.Application.Abstractions.Clients.Guidance;
using SchoolAccount.Application.Extensions;
using SchoolAccount.Web.Mvc.Features.Shared.Formatting;

namespace SchoolAccount.Web.Mvc.Features.Shared.StepByStep;

public class StepByStepViewModelCollection
{
    public Guid Identifier { get; init; }
    public List<StepByStepViewModel> Steps { get; protected set; } = [];
    public bool RememberOpenedSteps { get; protected set; }

    protected StepByStepViewModelCollection(Guid identifier)
    {
        Identifier = identifier;
    }

    public static StepByStepViewModelCollection Create(Guid identifier)
    {
        return new StepByStepViewModelCollection(identifier);
    }

    public static StepByStepViewModelCollection Create(string identifier)
    {
        return new StepByStepViewModelCollection(identifier.AsGuid());
    }

    public StepByStepViewModelCollection AddStep(GuidanceStep step)
    {
        Dictionary<string, string[]> requiredClasses = new()
        {
            ["p"] = ["app-step-nav__paragraph"],
            ["ul"] = ["govuk-list govuk-list--bullet"],
            ["a"] = ["govuk-link"],
        };

        var model = new StepByStepViewModel(Steps.Count + 1)
        {
            Key = step.Key,
            Title = step.Title,
            Content = HtmlContentHelper.AddClassesToNodes(step.Body, requiredClasses),
        };

        Steps.Add(model);
        return this;
    }

    public StepByStepViewModelCollection AddSteps(IEnumerable<GuidanceStep> steps)
    {
        foreach (var step in steps)
        {
            AddStep(step);
        }

        return this;
    }

    public StepByStepViewModelCollection RememberSteps()
    {
        RememberOpenedSteps = true;
        return this;
    }

    public string DetermineWrapperIdentifier()
    {
        return $"sbs-{Identifier}-wrapper";
    }

    public string DeterminePanelIdentifier(int index)
    {
        return $"sbs-{Identifier}-panel-{index}";
    }

    public bool HasItems()
    {
        return Steps.Count > 0;
    }
}
