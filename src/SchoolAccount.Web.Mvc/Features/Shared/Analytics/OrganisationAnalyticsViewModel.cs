using SchoolAccount.SharedKernel.Authentication;

namespace SchoolAccount.Web.Mvc.Features.Shared.Analytics;

public sealed class OrganisationAnalyticsViewModel(Organisation organisation)
{
    public string OrganisationId => organisation.Id.ToString();

    public string? Ukprn => organisation.Ukprn?.ToString();

    public string Category => organisation.Category.Id;

    public string? Laestab
    {
        get
        {
            var laCode = organisation.LocalAuthority?.Code?.ToString();
            var establishmentNumber = organisation.EstablishmentNumber?.ToString();

            return
                organisation.IsEstablishment
                && !string.IsNullOrWhiteSpace(laCode)
                && !string.IsNullOrWhiteSpace(establishmentNumber)
                ? $"{laCode.PadLeft(3, '0')}{establishmentNumber.PadLeft(4, '0')}"
                : null;
        }
    }
}
