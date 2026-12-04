using DialDen.RLS.Abstractions.Applications;

namespace DialDen.RLS.JobApplications;

public sealed record EducationAssessment
{
    private EducationAssessment() { }

    public EducationAssessment(bool? originalMet, double confidence, string? evidence, int? evidenceEntry = null)
    {
        if (!double.IsFinite(confidence) || confidence is < 0 or > 1)
            throw new ArgumentOutOfRangeException(nameof(confidence));
        if (evidence?.Length > 4000)
            throw new ArgumentOutOfRangeException(nameof(evidence));
        if (evidenceEntry < 0)
            throw new ArgumentOutOfRangeException(nameof(evidenceEntry));
        var hasEvidence = !string.IsNullOrWhiteSpace(evidence) && evidenceEntry is not null;
        OriginalMet = hasEvidence ? originalMet : false;
        Confidence = !hasEvidence && originalMet is not false ? 0 : confidence;
        Evidence = OriginalMet is false ? null : evidence;
        EvidenceEntry = OriginalMet is false ? null : evidenceEntry;
    }

    public bool? OriginalMet { get; private init; }
    public double Confidence { get; private init; }
    public string? Evidence { get; private init; }
    public int? EvidenceEntry { get; private init; }
    public bool? OverrideMet { get; private init; }
    public string? Note { get; private init; }

    public ApplicationReviewGroup ReviewGroup => OverrideMet switch
    {
        true => ApplicationReviewGroup.Qualified,
        false => ApplicationReviewGroup.Disqualified,
        null when OriginalMet is false => ApplicationReviewGroup.Disqualified,
        null when OriginalMet is null || Confidence < 0.85 => ApplicationReviewGroup.Verify,
        null => ApplicationReviewGroup.Qualified
    };

    public EducationAssessment Review(bool? overrideMet, string note)
    {
        ArgumentNullException.ThrowIfNull(note);
        if (note.Length > 4000)
            throw new ArgumentOutOfRangeException(nameof(note));
        return this with { OverrideMet = overrideMet, Note = note };
    }

    public Abstractions.Applications.EducationAssessment ToResponse() =>
        new(OriginalMet, Confidence, Evidence, OverrideMet, Note ?? "", ReviewGroup, EvidenceEntry);
}
