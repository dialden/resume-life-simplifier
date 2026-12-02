using System.Text.Json.Serialization;
using DialDen.RLS.Abstractions.Languages;

namespace DialDen.RLS.Abstractions.Postings;

public sealed record LanguageRequirement(
    [property: JsonRequired] SupportedLanguage Language,
    [property: JsonRequired] LanguageProficiency Proficiency,
    [property: JsonRequired] LanguageSkill Skill);
