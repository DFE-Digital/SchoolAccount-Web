namespace SchoolAccount.Web.Mvc.Features.Shared.LinkList;

public class LinkListViewModel
{
    public List<LinkItem> Links { get; init; } = [];
}

public class LinkItem
{
    public string Title { get; init; }

    public Uri Url { get; init; }

    public string Description { get; init; }

    public string LastUpdated { get; init; }
}
