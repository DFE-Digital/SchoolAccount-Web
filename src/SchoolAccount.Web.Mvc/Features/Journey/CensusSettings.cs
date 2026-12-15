using System.ComponentModel.DataAnnotations;

namespace SchoolAccount.Web.Mvc.Features.Journey;

public sealed class CensusSettings
{
    public const string SectionName = "Census";

    [Required]
    public string CurrentOpenCensus { get; set; } = string.Empty;
}
