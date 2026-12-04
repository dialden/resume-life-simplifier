using DialDen.RLS.Tests.Core.Drivers.RLS;
using Shouldly;

namespace DialDen.RLS.Tests.Core.Dsl.UseCases;

public sealed class LanguageReviewVerification(
    VoidValue response, UseCaseContext context, IRLSDriver driver, int postingId, int applicationId,
    string language, string skill) : ResponseVerification<VoidValue>(response, context)
{
    public async Task IsSaved(string group, bool? verdict, string note)
    {
        var result = await driver.ListApplications(postingId);
        result.IsSuccess.ShouldBeTrue(result.IsFailure ? result.Error.ToString() : null);
        var application = result.Value.Single(item => item.Id == applicationId);
        application.ReviewGroup.ShouldBe(group);
        var assessment = application.LanguageAssessments.ShouldNotBeNull()
            .Single(item => item.Language == language && item.Skill == skill);
        assessment.OverrideMet.ShouldBe(verdict);
        assessment.Note.ShouldBe(note);
    }
}