namespace DialDen.RLS.Tests.Core.Drivers.RLS.Dtos;

public sealed record CandidateComparison(
    string Name, string? EducationEvidence, IReadOnlyList<CandidateLanguageComparison> LanguageAssessments);
