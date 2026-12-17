namespace SchoolAccount.Web.Mvc.Features.Shared.Formatting;

public class StatusFormatter
{
    public const string CollectUnavailableStatus = "Unavailable";
    public const string CollectNoDataStatus = "No_Data";
    public const string StatusUnavailableLabel = "Status unavailable";

    public string FormatStatus(string status)
    {
        return status is CollectUnavailableStatus ? StatusUnavailableLabel : status;
    }
}
