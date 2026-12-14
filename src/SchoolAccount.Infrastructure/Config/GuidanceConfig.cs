namespace SchoolAccount.Infrastructure.Config;

public class GuidanceConfig
{
    public const string SectionName = "Guidance";

    // Azurite serves the guidance from a public container over http, where a token can't be sent
    public bool AnonymousAccess { get; set; }
}
