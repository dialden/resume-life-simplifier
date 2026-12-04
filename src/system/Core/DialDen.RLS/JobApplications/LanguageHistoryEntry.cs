using DialDen.RLS.Abstractions.Applications;
using DialDen.RLS.Abstractions.Languages;

namespace DialDen.RLS.JobApplications;

public sealed class LanguageHistoryEntry(
    int position, string language, LanguageProficiency? proficiency, LanguageSkill? skill, string? originalProficiency)
{
    public int Position { get; private set; } = position;
    public string Language { get; private set; } = language;
    public LanguageProficiency? Proficiency { get; private set; } = proficiency;
    public LanguageSkill? Skill { get; private set; } = skill;
    public string? OriginalProficiency { get; private set; } = originalProficiency;

    public ExtractedLanguage ToExtractedLanguage() => new(Language, Proficiency, Skill, OriginalProficiency);

    public static LanguageHistoryEntry? FromResume(int position, ResumeLanguageInformation information)
    {
        var language = information.Language.Trim().ToLowerInvariant() switch
        {
            "english" or "anglais" => "English",
            "french" or "français" or "francais" => "French",
            _ => null
        };
        if (language is null)
            return null;

        var original = information.Proficiency?.Trim();
        var proficiency = original switch
        {
            "Beginner" => LanguageProficiency.Beginner,
            "Intermediate" => LanguageProficiency.Intermediate,
            "Advanced" => LanguageProficiency.Advanced,
            "Fluent" when information.Skill is null => LanguageProficiency.Advanced,
            "Langue maternelle" or "Native" or "Native speaker" or "Mother tongue"
                or "Bilingue" or "Bilingual" or "Parfaitement bilingue"
                when information.Skill is null => LanguageProficiency.Advanced,
            _ => (LanguageProficiency?)null
        };
        var retainOriginal = information.Skill is not null
            || original is null
            || proficiency is null
            || original is not ("Fluent" or "Bilingual" or "Bilingue"
                or "Perfectly bilingual" or "Parfaitement bilingue"
                or "Native" or "Native speaker" or "Mother tongue"
                or "Langue maternelle");
        return new LanguageHistoryEntry(position, language, proficiency, information.Skill,
            retainOriginal && !string.IsNullOrEmpty(original) ? original : null);
    }
}
