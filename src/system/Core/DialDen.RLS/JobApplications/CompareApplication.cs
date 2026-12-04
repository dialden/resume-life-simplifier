using DialDen.RLS.Abstractions.Applications;
using DialDen.RLS.Postings;

namespace DialDen.RLS.JobApplications;

internal sealed class CompareApplication(
    IApplicationsArchive applications, IPostingsArchive postings, ICriteriaComparison comparison)
    : ICompareApplication
{
    public async Task<bool> Compare(int postingId, int applicationId, CancellationToken cancellationToken)
    {
        var application = await applications.Find(postingId, applicationId, cancellationToken)
            ?? throw new InvalidOperationException($"Application {applicationId} on posting {postingId} was not found.");
        if (application.Status != ApplicationStatus.AwaitingComparison)
            return false;
        var posting = await postings.FindById(postingId, cancellationToken)
            ?? throw new InvalidOperationException($"Posting {postingId} was not found.");
        var requirements = posting.LanguageRequirements ?? [];
        var languages = application.ExtractedLanguages ?? [];
        var education = application.ExtractedEducation ?? [];
        var criteria = await comparison.Compare(posting.RequiredEducation, requirements,
            education, languages, cancellationToken);
        application.CompleteComparison(criteria);
        return await applications.Save(application, cancellationToken);
    }

    public async Task<bool> RecordFailure(int postingId, int applicationId, CancellationToken cancellationToken)
    {
        var application = await applications.Find(postingId, applicationId, cancellationToken)
            ?? throw new InvalidOperationException($"Application {applicationId} on posting {postingId} was not found.");
        if (application.Status != ApplicationStatus.AwaitingComparison)
            return false;
        application.FailComparison();
        return await applications.Save(application, cancellationToken);
    }
}
