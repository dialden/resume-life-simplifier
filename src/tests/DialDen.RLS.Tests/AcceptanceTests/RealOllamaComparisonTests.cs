using DialDen.RLS.Tests.Fixtures;

namespace DialDen.RLS.Tests.AcceptanceTests;

public class RealOllamaComparisonTests(TestHarness harness)
{
    [Trait("Category", "Acceptance")]
    [Trait("ExternalSystems", "Real")]
    [Theory, CombinatorialData]
    public async Task CandidatesWithMatchingEducationQualify(
        Channel channel,
        [CombinatorialValues("computer-science-graduate.pdf", "computer-science-graduate.docx")] string resume)
    {
        const string qualification = "Bachelor of Science in Computer Science";
        await harness.For(ExternalSystems.Real).Through(channel)
            .Given().Posting().WithRequiredEducation(qualification).PublishedTo()
            .When().ApplyToPosting().WithResume(resume)
            .Then().ShouldSucceed()
                .And().ApplicationForPosting("posting")
                    .EventuallyQualifiesWithEducationEvidenceFrom(qualification);
    }
}
