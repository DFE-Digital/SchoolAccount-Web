using AngleSharp.Dom;

namespace SchoolAccount.IntegrationTests.Common.Pages;

public class JourneyPage : AngleSharpPage
{
    public JourneyStepsElement GetStepsComponent()
    {
        return new JourneyStepsElement(
            Document.QuerySelector("div.app-step-nav[data-module='appstepnav']")
        );
    }

    public string? GetGuidanceStyle()
    {
        return Document.QuerySelector("[data-guidance-style]")?.GetAttribute("data-guidance-style");
    }

    public string? GetFirstTag()
    {
        return GetTextBySelector(".govuk-tag");
    }

    public string? GetFirstCaption()
    {
        return GetTextBySelector("span.govuk-caption-xl");
    }

    public IReadOnlyList<(string Key, string Value)> GetSummaryListRows()
    {
        return Document
            .QuerySelectorAll("dl.govuk-summary-list div.govuk-summary-list__row")
            .Select(row =>
                (
                    Key: row.QuerySelector(".govuk-summary-list__key")!.TextContent.Trim(),
                    Value: row.QuerySelector(".govuk-summary-list__value")!.TextContent.Trim()
                )
            )
            .ToList();
    }

    public IReadOnlyDictionary<string, string> GetSummaryListPairs()
    {
        return GetSummaryListRows().ToDictionary(row => row.Key, row => row.Value);
    }

    public bool HasTable()
    {
        return Document.QuerySelector(".govuk-table") is not null;
    }

    public IReadOnlyList<string> GetTableHeaders()
    {
        return Document
            .QuerySelectorAll("table.govuk-table thead th.govuk-table__header")
            .Select(header => Normalise(header.TextContent))
            .ToList();
    }

    public IReadOnlyList<IReadOnlyList<string>> GetTableRows()
    {
        return Document
            .QuerySelectorAll("table.govuk-table tbody tr")
            .Select(row =>
                (IReadOnlyList<string>)
                    row.QuerySelectorAll("td.govuk-table__cell")
                        .Select(cell => Normalise(cell.TextContent))
                        .ToList()
            )
            .ToList();
    }

    public IReadOnlyList<IReadOnlyDictionary<string, string>> GetTableCellByHeader()
    {
        var headers = GetTableHeaders();

        return GetTableRows()
            .Select(cells =>
                (IReadOnlyDictionary<string, string>)
                    cells
                        .Select(
                            (value, index) =>
                                (
                                    Key: index < headers.Count ? headers[index] : $"Column{index}",
                                    Value: value
                                )
                        )
                        .ToDictionary(cell => cell.Key, cell => cell.Value)
            )
            .ToList();
    }

    public class JourneyStepsElement(IElement? wrapper)
    {
        public bool IsPresent => wrapper is not null;

        public IReadOnlyList<JourneyStepElement> GetSteps()
        {
            return wrapper?.QuerySelectorAll("li").Select(li => new JourneyStepElement(li)).ToList()
                ?? [];
        }

        public class JourneyStepElement(IElement element)
        {
            public string GetId()
            {
                return element.Id ?? string.Empty;
            }

            public string? GetTitle()
            {
                return GetNormalisedText(element.QuerySelector("span.js-step-title"));
            }
        }
    }

    public JourneyGuidanceLinksElement GetGuidanceLinksComponent()
    {
        return new JourneyGuidanceLinksElement(Document.QuerySelector("ul.govuk-task-list"));
    }

    public class JourneyGuidanceLinksElement(IElement? wrapper)
    {
        public IReadOnlyList<JourneyGuidanceLinkElement> GetLinks()
        {
            return wrapper
                ?.QuerySelectorAll("li.govuk-task-list__item")
                .Select(li => new JourneyGuidanceLinkElement(li))
                .ToList()
                ?? [];
        }

        public class JourneyGuidanceLinkElement(IElement element)
        {
            private IElement? Anchor => element.QuerySelector("a.govuk-task-list__link");

            private IElement? Hint => element.QuerySelector(".govuk-task-list__hint");

            public string? GetTitle()
            {
                return GetNormalisedText(Anchor);
            }

            public string? GetHref()
            {
                return Anchor?.GetAttribute("href");
            }

            public string? GetTarget()
            {
                return Anchor?.GetAttribute("target");
            }

            public string? GetRel()
            {
                return Anchor?.GetAttribute("rel");
            }

            public string? GetDescription()
            {
                return GetNormalisedText(Hint?.QuerySelector("p.govuk-body"));
            }

            public string? GetLastUpdated()
            {
                return GetNormalisedText(Hint?.QuerySelector("p.govuk-body-s"));
            }
        }
    }
}
