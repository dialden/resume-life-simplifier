using DialDen.RLS.Abstractions.Languages;

namespace DialDen.RLS.JobApplications;

public sealed record LanguageComparisonResult(
    SupportedLanguage Language, LanguageSkill Skill, LanguageProficiency RequiredProficiency,
    bool? Met, double Confidence, int? EvidenceEntry);