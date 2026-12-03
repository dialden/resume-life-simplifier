using DialDen.RLS.Abstractions.Applications;
using DialDen.RLS.Abstractions.Languages;

namespace DialDen.RLS.JobApplications;

public sealed class LanguageAssessment
{
    private LanguageAssessment() { }

    public LanguageAssessment(SupportedLanguage language, LanguageSkill skill, LanguageProficiency requiredProficiency,
        bool? originalMet, int? evidenceIndex)
    {
        Language = language;
        Skill = skill;
        RequiredProficiency = requiredProficiency;
        OriginalMet = originalMet;
        EvidenceIndex = evidenceIndex;
    }

    public SupportedLanguage Language { get; private set; }
    public LanguageSkill Skill { get; private set; }
    public LanguageProficiency RequiredProficiency { get; private set; }
    public bool? OriginalMet { get; private set; }
    public int? EvidenceIndex { get; private set; }
    public bool? OverrideMet { get; private set; }
    public string? Note { get; private set; }
    public bool? EffectiveMet => OverrideMet ?? OriginalMet;

    public void Review(bool? overrideMet, string note)
    {
        ArgumentNullException.ThrowIfNull(note);
        if (note.Length > 4000)
            throw new ArgumentOutOfRangeException(nameof(note));
        OverrideMet = overrideMet;
        Note = note;
    }

    public LanguageCriterionAssessment ToResponse() => new(
        Language, Skill, RequiredProficiency, OriginalMet,
        EvidenceIndex is { } index ? [index] : [], OverrideMet, Note ?? "");
}