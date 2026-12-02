using DialDen.RLS.JobSites;

namespace DialDen.RLS.Worker.Root;

/// <summary>A test-only job site whose responses are provided by WireMock.</summary>
internal sealed class StubJobSite(string id, string name, HttpClient httpClient) : IJobSite, IDisposable
{
    public string Id => id;

    public string Name => name;

    public async Task Publish(JobSitePosting posting, CancellationToken cancellationToken)
    {
        var publicListingQuery = posting.PublicListingUrl is null
            ? ""
            : $"&publicListingUrl={Uri.EscapeDataString(posting.PublicListingUrl.AbsoluteUri)}";
        var educationQuery = posting.RequiredEducation is null
            ? ""
            : $"&requiredEducation={Uri.EscapeDataString(posting.RequiredEducation)}";
        var languageRequirements = posting.LanguageRequirements;
        var languageQuery = languageRequirements is null
            ? ""
            : LanguageQuery("frenchSpeaking", languageRequirements.FrenchSpeaking)
                + LanguageQuery("frenchWriting", languageRequirements.FrenchWriting)
                + LanguageQuery("englishSpeaking", languageRequirements.EnglishSpeaking)
                + LanguageQuery("englishWriting", languageRequirements.EnglishWriting);
        using var response = await httpClient.PostAsync(
            $"publish/{Uri.EscapeDataString(Id)}?postingId={posting.PostingId}{publicListingQuery}{educationQuery}{languageQuery}",
            content: null,
            cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    private static string LanguageQuery(string key, JobSiteLanguageProficiency? proficiency) =>
        proficiency is null ? "" : $"&{key}={proficiency.Value}";

    public void Dispose() => httpClient.Dispose();
}
