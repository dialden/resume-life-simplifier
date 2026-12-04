namespace DialDen.RLS.Tests.Core.Dsl.Scenario.Then;

public class ThenSuccessAnd<TSuccessResponse, TSuccessVerification>
    where TSuccessVerification : ResponseVerification<TSuccessResponse>
{
    private readonly ThenStage<TSuccessResponse, TSuccessVerification> _stage;

    internal ThenSuccessAnd(ThenStage<TSuccessResponse, TSuccessVerification> stage)
    {
        _stage = stage;
    }

    public ThenPosting<TSuccessResponse, TSuccessVerification> Posting() => new(_stage);

    public ThenReviewedApplications<TSuccessResponse, TSuccessVerification> ReviewedApplications() => new(_stage);
    public ThenEducationReview<TSuccessResponse, TSuccessVerification> EducationReview() => new(_stage);
    public ThenLanguageReview<TSuccessResponse, TSuccessVerification> LanguageReview() => new(_stage);
    public ThenCandidateComparison<TSuccessResponse, TSuccessVerification> CandidateComparison() => new(_stage);

    public ThenPostingPages<TSuccessResponse, TSuccessVerification> PostingPages() => new(_stage);

    public ThenPublicListing<TSuccessResponse, TSuccessVerification> PublicListing() => new(_stage);

    public ThenApplication<TSuccessResponse, TSuccessVerification> ApplicationForPosting(string idAlias)
        => new(_stage, idAlias);
}
