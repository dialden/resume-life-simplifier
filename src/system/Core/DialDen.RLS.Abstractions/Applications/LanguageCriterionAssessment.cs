using DialDen.RLS.Abstractions.Languages;

namespace DialDen.RLS.Abstractions.Applications;

public sealed record LanguageCriterionAssessment(
    SupportedLanguage Language, LanguageSkill Skill, LanguageProficiency RequiredProficiency,
    bool? Met, double Confidence, IReadOnlyList<int> EvidenceIndexes,
    bool? OverrideMet, string Note, ApplicationReviewGroup ReviewGroup);