using DialDen.RLS.Tests.Core.Dsl.UseCases;

namespace DialDen.RLS.Tests.Core.Dsl.Scenario.When;

public sealed class WhenReviewLanguage(UseCaseDsl app, ScenarioDsl scenario, Func<Task> setup, string language, string skill)
    : BaseWhen<VoidValue, LanguageReviewVerification>(app, scenario, setup)
{
    private bool? _verdict;
    private string _note = "";

    public WhenReviewLanguage MarkMet() { _verdict = true; return this; }
    public WhenReviewLanguage MarkNotMet() { _verdict = false; return this; }
    public WhenReviewLanguage WithNote(string note) { _note = note; return this; }

    protected override async Task<ExecutionResult<VoidValue, LanguageReviewVerification>> Execute(UseCaseDsl app) =>
        new(await app.RLS.ReviewLanguage().For(language, skill).WithVerdict(_verdict).WithNote(_note).Execute());
}