using System.Runtime.CompilerServices;
using DialDen.RLS.Tests.Core.Dsl.UseCases;

namespace DialDen.RLS.Tests.Core.Dsl.Scenario.Then;

public sealed class ThenEducationReview<TResponse, TVerification>(ThenStage<TResponse, TVerification> stage)
    where TVerification : ResponseVerification<TResponse>
{
    private readonly List<Func<EducationReviewVerification, Task>> _checks = [];

    public ThenEducationReview<TResponse, TVerification> IsSaved(string group, bool? verdict, string note)
    {
        _checks.Add(review => review.IsSaved(group, verdict, note));
        return this;
    }

    public ThenEducationReview<TResponse, TVerification> HasNoEvidenceLink()
    {
        _checks.Add(review => review.HasNoEvidenceLink());
        return this;
    }

    public ThenEducationReview<TResponse, TVerification> HasNoUnmetEducationRequirement()
    {
        _checks.Add(review => review.HasNoUnmetEducationRequirement());
        return this;
    }

    public TaskAwaiter GetAwaiter() => stage.ExecuteAndDispose(Execute).GetAwaiter();

    private async Task Execute()
    {
        var execution = await stage.GetExecutionResult();
        if (execution.Result.ShouldSucceed() is not EducationReviewVerification review)
            throw new InvalidOperationException("EducationReview requires reviewing education.");
        foreach (var check in _checks)
            await check(review);
    }
}
