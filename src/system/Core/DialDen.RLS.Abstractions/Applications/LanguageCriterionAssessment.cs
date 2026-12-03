using DialDen.RLS.Abstractions.Languages;

namespace DialDen.RLS.Abstractions.Applications;

public sealed record LanguageCriterionAssessment(
    SupportedLanguage Language, LanguageSkill Skill, LanguageProficiency RequiredProficiency,
    bool? Met, IReadOnlyList<int> EvidenceIndexes, bool? OverrideMet, string Note);