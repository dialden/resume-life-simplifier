using DialDen.RLS.Tests.Core.Drivers.RLS.Dtos;

namespace DialDen.RLS.Tests.Core.Drivers.ResumeAnalysis;

public interface IResumeAnalysisDriver
{
    Task ResetAndReturnNoContactsByDefault();

    Task FindsContactInformation(ExtractedContactInformation contacts, bool holdResponse);

    Task FindsEducation(
        ExtractedContactInformation contacts, IReadOnlyList<ExtractedEducation> education, bool holdResponse);

    Task FindsLanguages(
        ExtractedContactInformation contacts, IReadOnlyList<ExtractedEducation> education,
        IReadOnlyList<ExtractedLanguage> languages, bool holdResponse);

    Task ReturnsInvalidEducation(ExtractedContactInformation contacts);

    Task AssessesCriteria((bool? Met, double Confidence, string? Evidence, int? EvidenceEntry)? education,
        IReadOnlyList<(string Language, string Skill, bool? Met, double Confidence, int? EvidenceEntry)> languages);
    Task FailsEducationComparison();
    Task HoldEducationComparison();

    Task FailsAnalysis();
}
