using SchoolAccount.Application.Abstractions.Clients.Guidance;

namespace SchoolAccount.TestCommon.Builders.Abstractions.Clients.Guidance;

public class GuidanceImportantDateBuilder
{
    private DateOnly _date = new(2026, 10, 1);
    private string _label = "Return due";

    public static GuidanceImportantDateBuilder AnImportantDate()
    {
        return new GuidanceImportantDateBuilder();
    }

    public GuidanceImportantDateBuilder WithLabel(string label)
    {
        _label = label;
        return this;
    }

    public GuidanceImportantDateBuilder WithDate(int year, int month, int day)
    {
        _date = new DateOnly(year, month, day);
        return this;
    }

    public GuidanceImportantDate Build()
    {
        return new GuidanceImportantDate { Label = _label, Date = _date };
    }
}
