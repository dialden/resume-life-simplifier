using DialDen.RLS.Abstractions.Languages;
using DialDen.RLS.Abstractions.Postings;
using DialDen.RLS.JobSites;
using Microsoft.Extensions.Logging;

namespace DialDen.RLS.Postings;

internal sealed class PublishOnJobSite(
    IJobSitePublications jobSitePublications,
    IPostingsArchive postingsArchive,
    IEnumerable<IJobSite> jobSites,
    ILogger<PublishOnJobSite> logger) : IPublishOnJobSite
{
    public async Task Publish(PublishOnJobSiteRequest request, CancellationToken cancellationToken)
    {
        var publication = await jobSitePublications.Find(request.PostingId, request.JobSiteId, cancellationToken)
            ?? throw new InvalidOperationException(
                $"Posting {request.PostingId} was not requested on job site '{request.JobSiteId}'.");
        if (!publication.IsPending)
        {
            return;
        }

        var posting = await postingsArchive.FindById(request.PostingId, cancellationToken)
            ?? throw new InvalidOperationException($"Posting {request.PostingId} does not exist.");
        var jobSite = jobSites.SingleOrDefault(site => site.Id == request.JobSiteId);
        await jobSitePublications.Save(
            await PublishOn(jobSite, posting, publication, request.PublicListingUrl, cancellationToken),
            cancellationToken);
    }

    private async Task<JobSitePublication> PublishOn(
        IJobSite? jobSite,
        Posting posting,
        JobSitePublication publication,
        Uri? publicListingUrl,
        CancellationToken cancellationToken)
    {
        if (jobSite is null)
        {
            logger.LogWarning("Job site {JobSiteId} is not available to publish posting {PostingId}.",
                publication.JobSiteId, posting.Id);
            return publication.Fail();
        }

        try
        {
            await jobSite.Publish(
                new JobSitePosting(posting.Id, posting.Title, posting.Description,
                    publicListingUrl is null ? null : new Uri(
                        $"{publicListingUrl.AbsoluteUri}?referralJobSiteId={Uri.EscapeDataString(publication.JobSiteId)}"),
                    posting.RequiredEducation,
                    posting.LanguageRequirements is { } languages
                        ? new JobSiteLanguageRequirements(
                            FindProficiency(languages, SupportedLanguage.French, LanguageSkill.Spoken),
                            FindProficiency(languages, SupportedLanguage.French, LanguageSkill.Written),
                            FindProficiency(languages, SupportedLanguage.English, LanguageSkill.Spoken),
                            FindProficiency(languages, SupportedLanguage.English, LanguageSkill.Written))
                        : null),
                cancellationToken);
            return publication.Succeed();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "Job site {JobSiteId} did not accept posting {PostingId}.",
                publication.JobSiteId, posting.Id);
            return publication.Fail();
        }
    }

    private static JobSiteLanguageProficiency? FindProficiency(
        IReadOnlyList<LanguageRequirement> requirements, SupportedLanguage language, LanguageSkill skill) =>
        ToJobSiteProficiency(requirements.SingleOrDefault(item => item.Language == language && item.Skill == skill)?.Proficiency);

    private static JobSiteLanguageProficiency? ToJobSiteProficiency(LanguageProficiency? proficiency) =>
        proficiency switch
        {
            null => null,
            LanguageProficiency.Beginner => JobSiteLanguageProficiency.Beginner,
            LanguageProficiency.Intermediate => JobSiteLanguageProficiency.Intermediate,
            LanguageProficiency.Advanced => JobSiteLanguageProficiency.Advanced,
            _ => throw new ArgumentOutOfRangeException(nameof(proficiency), proficiency, null)
        };
}
