using SchoolAccount.Application.Abstractions.Clients.Guidance;

namespace SchoolAccount.TestCommon.Builders.Abstractions.Clients.Guidance;

public class GuidanceUnderstandStatusBuilder
{
    private string _description = "Nothing has been uploaded";
    private string _name = "No Data";

    public static GuidanceUnderstandStatusBuilder AUnderstandStatus()
    {
        return new GuidanceUnderstandStatusBuilder();
    }

    public GuidanceUnderstandStatusBuilder WithName(string name)
    {
        _name = name;
        return this;
    }

    public GuidanceUnderstandStatusBuilder WithDescription(string description)
    {
        _description = description;
        return this;
    }

    public GuidanceUnderstandStatus Build()
    {
        return new GuidanceUnderstandStatus { Name = _name, Description = _description };
    }
}
