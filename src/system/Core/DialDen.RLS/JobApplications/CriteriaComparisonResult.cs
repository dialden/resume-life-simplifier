namespace DialDen.RLS.JobApplications;

public sealed record CriteriaComparisonResult(
    EducationComparisonResult? Education, IReadOnlyList<LanguageComparisonResult> Languages);