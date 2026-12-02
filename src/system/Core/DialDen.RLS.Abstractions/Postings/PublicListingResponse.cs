namespace DialDen.RLS.Abstractions.Postings;

public sealed record PublicListingResponse(
    int Id, string Title, string Description, Uri PublicListingUrl, string? RequiredEducation = null)
{
    public IReadOnlyList<LanguageRequirement>? LanguageRequirements { get; init; }
}
