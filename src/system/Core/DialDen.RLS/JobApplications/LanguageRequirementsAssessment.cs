using DialDen.RLS.Abstractions.Applications;
using DialDen.RLS.Abstractions.Postings;

namespace DialDen.RLS.JobApplications;

internal static class LanguageRequirementsAssessment
{
    public static IReadOnlyList<LanguageAssessment> Assess(
        IReadOnlyList<LanguageRequirement>? requirements, IReadOnlyList<ExtractedLanguage>? languages)
    {
        if (languages is null)
            throw new InvalidOperationException("Extracted languages are unavailable.");

        return (requirements ?? []).Select(requirement =>
        {
            var relevant = languages.Select((language, index) => (language, index))
                .Where(item => item.language.Language == requirement.Language.ToString()
                    && (item.language.Skill is null || item.language.Skill == requirement.Skill)).ToArray();
            var evidence = relevant.Where(item => item.language.Skill == requirement.Skill
                    && item.language.Proficiency >= requirement.Proficiency)
                .Select(item => item.index).ToArray();
            bool? met = evidence.Length > 0 ? true
                : relevant.Length == 0 || relevant.Any(item => item.language.Skill is null || item.language.Proficiency is null)
                    ? null : false;
            return new LanguageAssessment(requirement.Language, requirement.Skill,
                requirement.Proficiency, met, evidence.Length > 0 ? evidence[0] : null);
        }).ToArray();
    }
}