namespace DialDen.RLS.Tests.Core.Drivers.RLS.Dtos;

public sealed record LanguageCriterionAssessment(
    string Language, string Skill, string RequiredProficiency, bool? Met, double Confidence, string? Evidence,
    IReadOnlyList<int> EvidenceIndexes, bool? OverrideMet, string Note, string ReviewGroup);