using DialDen.RLS.Abstractions.Languages;
using DialDen.RLS.Abstractions.Postings;

namespace DialDen.RLS.Postings;

public sealed class Posting(int id, string title, PostingStatus status, string? requiredEducation)
{
    private const int NewPostingId = 0;

    public int Id { get; private set; } = id;
    public string Title { get; private set; } = title;
    public PostingStatus Status { get; private set; } = status;
    public string Description { get; init; } = "";
    public string? RequiredEducation { get; private set; } = NormalizeEducation(requiredEducation);
    private readonly List<PostingLanguageRequirement> _languageRequirements = [];
    public IReadOnlyList<PostingLanguageRequirement> RequiredLanguages => _languageRequirements;
    public IReadOnlyList<LanguageRequirement>? LanguageRequirements => _languageRequirements.Count == 0
        ? null
        : _languageRequirements.OrderBy(requirement => requirement.Position)
            .Select(requirement => requirement.ToRequirement()).ToArray();

    public Posting(
        string title, string? requiredEducation = null,
        IReadOnlyList<LanguageRequirement>? languageRequirements = null)
        : this(NewPostingId, title, PostingStatus.Draft, requiredEducation)
    {
        if (languageRequirements is null)
            return;
        if (languageRequirements.Any(requirement => requirement is null
                || !Enum.IsDefined(requirement.Language)
                || !Enum.IsDefined(requirement.Skill)
                || !Enum.IsDefined(requirement.Proficiency))
            || languageRequirements.Select(requirement => (requirement.Language, requirement.Skill))
                .Distinct().Count() != languageRequirements.Count)
            throw new InvalidLanguageRequirementsException();

        _languageRequirements.AddRange(languageRequirements.Select((requirement, position) =>
            new PostingLanguageRequirement(position, requirement.Language, requirement.Proficiency, requirement.Skill)));
    }

    public void Publish()
    {
        if (Status == PostingStatus.Published)
        {
            throw new PostingAlreadyPublishedException();
        }

        Status = PostingStatus.Published;
    }

    private static string? NormalizeEducation(string? requiredEducation) =>
        string.IsNullOrWhiteSpace(requiredEducation) ? null : requiredEducation;
}
