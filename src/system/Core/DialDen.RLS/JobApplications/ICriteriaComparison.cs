using DialDen.RLS.Abstractions.Applications;
using DialDen.RLS.Abstractions.Postings;

namespace DialDen.RLS.JobApplications;

public interface ICriteriaComparison
{
    Task<CriteriaComparisonResult> Compare(
        string? educationRequirement, IReadOnlyList<LanguageRequirement> languageRequirements,
        IReadOnlyList<ExtractedEducation> education, IReadOnlyList<ExtractedLanguage> languages,
        CancellationToken cancellationToken);
}