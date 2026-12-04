using DialDen.RLS.Abstractions.Applications;
using DialDen.RLS.Abstractions.Postings;

namespace DialDen.RLS.JobApplications;

internal static class UnmetApplicationRequirements
{
    public static UnmetRequirements? For(ApplicationStatus status, string? educationRequirement,
        Abstractions.Applications.EducationAssessment? education, IReadOnlyList<LanguageCriterionAssessment>? languages)
    {
        if (status != ApplicationStatus.Ready)
            return null;
        return new UnmetRequirements(
            education?.ReviewGroup == ApplicationReviewGroup.Disqualified ? educationRequirement : null,
            (languages ?? []).Where(assessment => (assessment.OverrideMet ?? assessment.Met) is false)
                .Select(assessment => new LanguageRequirement(assessment.Language, assessment.RequiredProficiency, assessment.Skill))
                .ToArray());
    }
}