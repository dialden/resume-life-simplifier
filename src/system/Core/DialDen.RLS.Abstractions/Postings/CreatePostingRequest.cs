namespace DialDen.RLS.Abstractions.Postings;

/// <summary>Creates a posting with its title, required description, and optional requirements.</summary>
public sealed record CreatePostingRequest(string Title, string Description, string? RequiredEducation = null)
{
    public IReadOnlyList<LanguageRequirement>? LanguageRequirements { get; init; }
}
