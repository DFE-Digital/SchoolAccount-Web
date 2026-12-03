using System.ComponentModel.DataAnnotations;

namespace SchoolAccount.Web.Mvc.Authentication.Models;

public class AuthenticationSettings
{
    public const string SectionName = "OpenIDConnectSettings";

    [Required]
    public required string Authority { get; init; }

    [Required]
    public required string ClientId { get; init; }

    [Required]
    public required string ClientSecret { get; init; }

    [Required]
    public required string LegacyClientId { get; init; }
}
