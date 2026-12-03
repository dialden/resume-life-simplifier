using System.Runtime.CompilerServices;
using DialDen.RLS.Tests.Core.Dsl.UseCases;
using Shouldly;

namespace DialDen.RLS.Tests.Core.Dsl.Scenario.Then;

public sealed class ThenLanguageReview<TResponse, TVerification>(ThenStage<TResponse, TVerification> stage)
    where TVerification : ResponseVerification<TResponse>
{
    private string _group = "";
    private bool? _verdict;
    private string _note = "";

    public ThenLanguageReview<TResponse, TVerification> IsSaved(string group, bool? verdict, string note)
    {
        _group = group;
        _verdict = verdict;
        _note = note;
        return this;
    }

    public TaskAwaiter GetAwaiter() => stage.ExecuteAndDispose(Execute).GetAwaiter();

    private async Task Execute()
    {
        var execution = await stage.GetExecutionResult();
        var verification = execution.Result.ShouldSucceed();
        await verification.ShouldBeOfType<LanguageReviewVerification>().IsSaved(_group, _verdict, _note);
    }
}