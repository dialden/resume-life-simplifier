using DialDen.RLS.Tests.Fixtures;
using DialDen.RLS.Tests.Core.Dsl.Scenario.When;

namespace DialDen.RLS.Tests.AcceptanceTests;

public class RealOllamaComparisonTests(TestHarness harness)
{
    [Trait("Category", "Acceptance")]
    [Trait("ExternalSystems", "Real")]
    [Theory, CombinatorialData]
    public async Task RecruitersCanSeeDefaultResumeContactInformation(
        [CombinatorialValues(Channel.API)] Channel channel,
        [CombinatorialValues(ResumeFormat.Docx)] ResumeFormat format)
    {
        await harness.For(ExternalSystems.Real).Through(channel)
            .Given().Posting().PublishedTo()
            .When().ApplyToPosting().WithResume(Resumes.SingleColumn()
                .AddSection("Experience", "Software engineer")
                .As(format))
            .Then().ShouldSucceed()
                .And().ApplicationForPosting("posting")
                    .EventuallyHasExtractedNameAndEmail("Alex Example", "alex@example.com");
    }

    [Trait("Category", "Acceptance")]
    [Trait("ExternalSystems", "Real")]
    [Theory, CombinatorialData]
    public async Task RecruitersCanSeeCustomizedResumeContactInformation(
        [CombinatorialValues(Channel.API)] Channel channel,
        [CombinatorialValues(ResumeFormat.Docx)] ResumeFormat format)
    {
        await harness.For(ExternalSystems.Real).Through(channel)
            .Given().Posting().PublishedTo()
            .When().ApplyToPosting().WithResume(Resumes.SingleColumn()
                .WithHeader("Sam Example")
                .AddSection("Experience", "Software engineer")
                .WithFooter("sam@example.com")
                .As(format))
            .Then().ShouldSucceed()
                .And().ApplicationForPosting("posting")
                    .EventuallyHasExtractedNameAndEmail("Sam Example", "sam@example.com");
    }

    [Trait("Category", "Acceptance")]
    [Trait("ExternalSystems", "Real")]
    [Theory, CombinatorialData]
    public async Task CandidatesWithPerfectlyMatchingEducationQualify(
        [CombinatorialValues(Channel.API)] Channel channel,
        [CombinatorialValues(ResumeFormat.Docx)] ResumeFormat format)
    {
        const string qualification = "Bachelor of Science in Computer Science";
        await harness.For(ExternalSystems.Real).Through(channel)
            .Given().Posting().WithRequiredEducation(qualification).PublishedTo()
            .When().ApplyToPosting().WithResume(Resumes.SingleColumn()
                .AddSection("Education", qualification)
                .As(format))
            .Then().ShouldSucceed()
                .And().ApplicationForPosting("posting")
                    .EventuallyQualifiesWithEducationEvidenceFrom(qualification);
    }

    [Trait("Category", "Acceptance")]
    [Trait("ExternalSystems", "Real")]
    [Theory, CombinatorialData]
    public async Task CandidatesWithBetterMatchingEducationQualify(
        [CombinatorialValues(Channel.API)] Channel channel,
        [CombinatorialValues(ResumeFormat.Docx)] ResumeFormat format)
    {
        await harness.For(ExternalSystems.Real).Through(channel)
            .Given().Posting().WithRequiredEducation("DEC en soins infirmiers").PublishedTo()
            .When().ApplyToPosting().WithResume(Resumes.SingleColumn()
                .AddSection("Education", "BAC en soins infirmiers")
                .As(format))
            .Then().ShouldSucceed()
                .And().ApplicationForPosting("posting")
                    .EventuallyQualifiesWithEducationEvidenceFrom("BAC en soins infirmiers");
    }

    [Trait("Category", "Acceptance")]
    [Trait("ExternalSystems", "Real")]
    [Theory, CombinatorialData]
    public async Task CandidatesWithLesserMatchingEducationAreDisqualified(
        [CombinatorialValues(Channel.API)] Channel channel,
        [CombinatorialValues(ResumeFormat.Docx)] ResumeFormat format)
    {
        await harness.For(ExternalSystems.Real).Through(channel)
            .Given().Posting().WithRequiredEducation("BAC en soins infirmiers").PublishedTo()
            .When().ApplyToPosting().WithResume(Resumes.SingleColumn()
                .AddSection("Education", "DEC en soins infirmiers")
                .As(format))
            .Then().ShouldSucceed()
                .And().ApplicationForPosting("posting")
                    .EventuallyIsDisqualified();
    }

    [Trait("Category", "Acceptance")]
    [Trait("ExternalSystems", "Real")]
    [Theory, CombinatorialData]
    public async Task CandidatesWithUnmetEducationRequirementAreDisqualified(
        [CombinatorialValues(Channel.API)] Channel channel,
        [CombinatorialValues(ResumeFormat.Docx)] ResumeFormat format)
    {
        await harness.For(ExternalSystems.Real).Through(channel)
            .Given().Posting().WithRequiredEducation("Bachelor of Science in Computer Science").PublishedTo()
            .When().ApplyToPosting().WithResume(Resumes.SingleColumn()
                .AddSection("Education", "High school diploma")
                .As(format))
            .Then().ShouldSucceed()
                .And().ApplicationForPosting("posting").EventuallyIsDisqualified();
    }
}
