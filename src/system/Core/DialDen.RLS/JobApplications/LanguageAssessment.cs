using DialDen.RLS.Abstractions.Applications;
using DialDen.RLS.Abstractions.Languages;

namespace DialDen.RLS.JobApplications;

public sealed class LanguageAssessment
{
    private LanguageAssessment() { }

    public LanguageAssessment(SupportedLanguage language, LanguageSkill skill, LanguageProficiency requiredProficiency,
        bool? originalMet, double confidence, int? evidenceIndex)
    {
        Language = language;
        Skill = skill;
        RequiredProficiency = requiredProficiency;
        SetAssessment(originalMet, confidence, evidenceIndex);
    }

    public SupportedLanguage Language { get; private set; }
    public LanguageSkill Skill { get; private set; }
    public LanguageProficiency RequiredProficiency { get; private set; }
    public bool? OriginalMet { get; private set; }
    public double Confidence { get; private set; }
    public int? EvidenceIndex { get; private set; }
    public bool? OverrideMet { get; private set; }
    public string? Note { get; private set; }
    public bool? EffectiveMet => OverrideMet ?? OriginalMet;
    public ApplicationReviewGroup ReviewGroup => OverrideMet switch
    {
        true => ApplicationReviewGroup.Qualified,
        false => ApplicationReviewGroup.Disqualified,
        null when OriginalMet is false => ApplicationReviewGroup.Disqualified,
        null when OriginalMet is null || Confidence < 0.85 => ApplicationReviewGroup.Verify,
        null => ApplicationReviewGroup.Qualified
    };

    public void Reassess(LanguageComparisonResult result)
    {
        RequiredProficiency = result.RequiredProficiency;
        SetAssessment(result.Met, result.Confidence, result.EvidenceEntry);
    }

    private void SetAssessment(bool? originalMet, double confidence, int? evidenceIndex)
    {
        if (!double.IsFinite(confidence) || confidence is < 0 or > 1)
            throw new ArgumentOutOfRangeException(nameof(confidence));
        if (evidenceIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(evidenceIndex));
        var hasEntry = evidenceIndex is not null;
        OriginalMet = hasEntry ? originalMet : false;
        Confidence = !hasEntry && originalMet is not false ? 0 : confidence;
        EvidenceIndex = OriginalMet is false ? null : evidenceIndex;
    }

    public void Review(bool? overrideMet, string note)
    {
        ArgumentNullException.ThrowIfNull(note);
        if (note.Length > 4000)
            throw new ArgumentOutOfRangeException(nameof(note));
        OverrideMet = overrideMet;
        Note = note;
    }

    public LanguageCriterionAssessment ToResponse() => new(
        Language, Skill, RequiredProficiency, OriginalMet, Confidence,
        EvidenceIndex is { } index ? [index] : [], OverrideMet, Note ?? "", ReviewGroup);
}