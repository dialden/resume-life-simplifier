namespace DialDen.RLS.Tests.Core.Drivers.RLS.Dtos;

public sealed record LanguageCriterionAssessment(
    string Language, string Skill, string RequiredProficiency, bool? Met, IReadOnlyList<int> EvidenceIndexes,
    bool? OverrideMet = null, string Note = "");