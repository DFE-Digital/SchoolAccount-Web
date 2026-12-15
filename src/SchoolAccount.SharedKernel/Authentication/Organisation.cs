namespace SchoolAccount.SharedKernel.Authentication;

public record Organisation
{
    public const string EstablishmentCategoryId = "001";
    public const string MultiAcademyTrustCategoryId = "010";

    public string Id { get; init; }

    public string Name { get; init; }

    public Category Category { get; init; }

    public string? Ukprn { get; init; }

    public LocalAuthority? LocalAuthority { get; init; }

    public string? EstablishmentNumber { get; init; }

    public bool IsEstablishment =>
        Category.Id.Equals(EstablishmentCategoryId, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The 3 digit LA code and 4 digit establishment number, or null when the organisation is
    /// not an establishment or is missing either part.
    /// </summary>
    public string? Laestab
    {
        get
        {
            var laCode = LocalAuthority?.Code;

            return
                IsEstablishment
                && !string.IsNullOrWhiteSpace(laCode)
                && !string.IsNullOrWhiteSpace(EstablishmentNumber)
                ? $"{laCode.PadLeft(3, '0')}{EstablishmentNumber.PadLeft(4, '0')}"
                : null;
        }
    }
}

public record Category
{
    public string Id { get; init; }

    public string Name { get; init; }
}

public record LocalAuthority
{
    public string Id { get; init; }

    public string Name { get; init; }

    public string Code { get; init; }
}
