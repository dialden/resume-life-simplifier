using DialDen.RLS.Abstractions.Languages;
using DialDen.RLS.Abstractions.Postings;

namespace DialDen.RLS.Postings;

public sealed class PostingLanguageRequirement(
    int position, SupportedLanguage language, LanguageProficiency proficiency, LanguageSkill skill)
{
    public int Position { get; private set; } = position;
    public SupportedLanguage Language { get; private set; } = language;
    public LanguageProficiency Proficiency { get; private set; } = proficiency;
    public LanguageSkill Skill { get; private set; } = skill;

    public LanguageRequirement ToRequirement() => new(Language, Proficiency, Skill);
}
