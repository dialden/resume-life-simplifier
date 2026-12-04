using DialDen.RLS.Tests.Core.Drivers.ResumeAnalysis;
using DialDen.RLS.Tests.Core.Drivers.RLS.Dtos;

namespace DialDen.RLS.Tests.Core.Dsl.External.ResumeAnalysis;

public sealed class ResumeAnalysisDsl(IResumeAnalysisDriver driver)
{
    public Task FailsAnalysis() => driver.FailsAnalysis();

    public Task Reset() => driver.ResetAndReturnNoContactsByDefault();

    public Task FindsContactInformation(ExtractedContactInformation contacts, bool holdResponse) =>
        driver.FindsContactInformation(contacts, holdResponse);

    public Task FindsEducation(
        ExtractedContactInformation contacts, IReadOnlyList<ExtractedEducation> education, bool holdResponse) =>
        driver.FindsEducation(contacts, education, holdResponse);

    public Task FindsLanguages(
        ExtractedContactInformation contacts, IReadOnlyList<ExtractedEducation> education,
        IReadOnlyList<ExtractedLanguage> languages, bool holdResponse) =>
        driver.FindsLanguages(contacts, education, languages, holdResponse);

    public Task ReturnsInvalidEducation(ExtractedContactInformation contacts) =>
        driver.ReturnsInvalidEducation(contacts);

    public Task AssessesCriteria((bool? Met, double Confidence, string? Evidence, int? EvidenceEntry)? education,
        IReadOnlyList<(string Language, string Skill, bool? Met, double Confidence, int? EvidenceEntry)> languages) =>
        driver.AssessesCriteria(education, languages);
    public Task FailsEducationComparison() => driver.FailsEducationComparison();
    public Task HoldEducationComparison() => driver.HoldEducationComparison();
}
