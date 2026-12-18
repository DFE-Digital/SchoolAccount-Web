namespace SchoolAccount.Web.Mvc.Features.Shared.LinkList;

public class LinkListViewModel
{
    public List<LinkItem> Links { get; set; } = [];
}

public class LinkItem
{
    public string Title { get; init; }
    public string Description { get; init; }
    public DateOnly LastUpdated { get; init; }
    public Uri Url { get; init; }
}
