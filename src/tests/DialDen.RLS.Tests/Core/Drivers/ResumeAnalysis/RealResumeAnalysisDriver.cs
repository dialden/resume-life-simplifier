using DialDen.RLS.Tests.Core.Drivers.RLS.Dtos;

namespace DialDen.RLS.Tests.Core.Drivers.ResumeAnalysis;

public sealed class RealResumeAnalysisDriver : IResumeAnalysisDriver
{
    public Task FailsAnalysis() =>
        throw new InvalidOperationException(
            "Controlling resume-analysis failures requires the stubbed external systems environment.");

    public Task ResetAndReturnNoContactsByDefault() => Task.CompletedTask;

    public Task FindsContactInformation(ExtractedContactInformation contacts, bool holdResponse) =>
        throw new InvalidOperationException(
            "Controlling resume-analysis responses requires the stubbed external systems environment.");

    public Task FindsEducation(
        ExtractedContactInformation contacts, IReadOnlyList<ExtractedEducation> education, bool holdResponse) =>
        throw new InvalidOperationException(
            "Controlling resume-analysis responses requires the stubbed external systems environment.");

    public Task FindsLanguages(
        ExtractedContactInformation contacts, IReadOnlyList<ExtractedEducation> education,
        IReadOnlyList<ExtractedLanguage> languages, bool holdResponse) =>
        throw new InvalidOperationException(
            "Controlling resume-analysis responses requires the stubbed external systems environment.");

    public Task ReturnsInvalidEducation(ExtractedContactInformation contacts) =>
        throw new InvalidOperationException(
            "Controlling resume-analysis responses requires the stubbed external systems environment.");

    public Task AssessesCriteria((bool? Met, double Confidence, string? Evidence, int? EvidenceEntry)? education,
        IReadOnlyList<(string Language, string Skill, bool? Met, double Confidence, int? EvidenceEntry)> languages) =>
        throw new InvalidOperationException(
            "Controlling criteria comparison responses requires the stubbed external systems environment.");

    public Task FailsEducationComparison() =>
        throw new InvalidOperationException(
            "Controlling education comparison responses requires the stubbed external systems environment.");

    public Task HoldEducationComparison() =>
        throw new InvalidOperationException(
            "Controlling education comparison responses requires the stubbed external systems environment.");
}
