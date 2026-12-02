using DialDen.RLS.Abstractions.Languages;

namespace DialDen.RLS.Abstractions.Applications;

public sealed record ExtractedLanguage(
    string Language, LanguageProficiency? Proficiency, LanguageSkill? Skill, string? OriginalProficiency);
