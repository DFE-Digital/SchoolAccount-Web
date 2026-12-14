using Microsoft.AspNetCore.Html;

namespace SchoolAccount.Web.Mvc.Features.Shared.StepByStep;

public class StepByStepViewModel(int index)
{
    public int Index { get; init; } = index;
    public string? Key { get; init; }
    public string Title { get; init; }
    public IHtmlContent Content { get; init; }
    public StepByStepStatusViewModel? Status { get; init; }
    public bool IsOpen { get; set; }

    // Content links between steps by key, e.g. href="#submit-return"
    public string ElementId()
    {
        return string.IsNullOrWhiteSpace(Key) ? $"step-{Index}" : Key;
    }

    public bool TryGetStatus(out StepByStepStatusViewModel status)
    {
        status = Status!;
        return Status is not null;
    }
}
