namespace DialDen.RLS.Tests.Core.Dsl.Scenario.When;

public sealed class WhenStage
{
    private readonly UseCaseDsl _app;
    private readonly ScenarioDsl _scenario;
    private readonly Func<Task> _setup;

    internal WhenStage(UseCaseDsl app, ScenarioDsl scenario, Func<Task> setup)
    {
        _app = app;
        _scenario = scenario;
        _setup = setup;
    }

    public WhenCreatePosting CreatePosting() => new(_app, _scenario, _setup);

    public WhenPublishPosting PublishPosting() => new(_app, _scenario, _setup);
    public WhenPublishPostingConcurrently PublishPostingConcurrently() => new(_app, _scenario, _setup);

    public WhenViewPosting ViewPosting() => new(_app, _scenario, _setup);

    public WhenViewPublicListing ViewPublicListing() => new(_app, _scenario, _setup);

    public WhenApplyToPosting ApplyToPosting() => new(_app, _scenario, _setup);

    public WhenResumeAnalysisCompletes ResumeAnalysisCompletes() => new(_app, _scenario, _setup);
    public WhenReviewEducation ReviewEducation() => new(_app, _scenario, _setup);
    public WhenReviewLanguage ReviewLanguage(string language, string skill) => new(_app, _scenario, _setup, language, skill);
    public WhenCompareCandidates CompareCandidates(params string[] names) => new(_app, _scenario, _setup, names);

    public WhenListPostings ListPostings() => new(_app, _scenario, _setup);
}
