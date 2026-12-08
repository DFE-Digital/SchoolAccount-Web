using SchoolAccount.Application.Features.Collect.Actions.GetAction;
using SchoolAccount.Application.Features.Collect.CensusStatuses;
using SchoolAccount.Application.Features.Collect.GetCensusJourney.Responses;
using SchoolAccount.SharedKernel.Authentication;
using static SchoolAccount.SharedKernel.Authentication.Organisation;

namespace SchoolAccount.Application.Features.Collect.GetCensusJourney;

public static class GetCensusJourneyMapper
{
    public static GetCensusJourneyResponse CreateGetCensusJourneyResponse(
        GetCensusJourneyContentResponse censusJourneyContentResult,
        List<GetCensusStatusesResponse> censusStatusesResult,
        GetActionResponse actionResult
    )
    {
        return new GetCensusJourneyResponse
        {
            Content = censusJourneyContentResult,
            SchoolStatuses = censusStatusesResult,
            Action = actionResult,
        };
    }

    public static Organisation TrustEstablishmentToOrganisation(
        GetAcademyEstablishmentResponse establishment
    )
    {
        return new Organisation
        {
            Id = establishment.Ukprn,
            Name = establishment.EstablishmentName,
            Ukprn = establishment.Ukprn,
            EstablishmentNumber = establishment.EstablishmentNumber,
            Category = new Category { Id = EstablishmentCategoryId, Name = "Establishment" },
            LocalAuthority = new()
            {
                Id = establishment.LocalAuthorityCode ?? string.Empty,
                Name = establishment.LocalAuthorityName ?? string.Empty,
                Code = establishment.LocalAuthorityCode ?? string.Empty,
            },
        };
    }
}
