using DialDen.RLS.Abstractions.Applications;
using DialDen.RLS.Abstractions.Languages;

namespace DialDen.RLS.JobApplications;

internal sealed class ReviewApplicationLanguage(IApplicationsArchive archive, IApplicationChanges changes)
    : IReviewApplicationLanguage
{
    public async Task<bool> Review(int postingId, int applicationId, SupportedLanguage language, LanguageSkill skill,
        ReviewLanguageRequest request, CancellationToken cancellationToken)
    {
        var application = await archive.Find(postingId, applicationId, cancellationToken);
        if (application is null)
            return false;
        if (application.Status != ApplicationStatus.Ready || application.ReviewVersion != request.Version
            || !application.LanguageAssessments.Any(item => item.Language == language && item.Skill == skill))
            throw new LanguageReviewConflictException();
        application.ReviewLanguage(language, skill, request.OverrideMet, request.Note
            ?? throw new ArgumentNullException(nameof(request.Note)));
        await changes.Record(postingId, applicationId, cancellationToken);
        if (!await archive.Save(application, cancellationToken))
            throw new LanguageReviewConflictException();
        return true;
    }
}