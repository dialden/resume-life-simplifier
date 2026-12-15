using DialDen.RLS.Tests.Fixtures;
using DialDen.RLS.Tests.Core.Dsl.Scenario.When;

namespace DialDen.RLS.Tests.AcceptanceTests;

public class RealOllamaComparisonTests(TestHarness harness)
{
    [Trait("Category", "Acceptance")]
    [Trait("ExternalSystems", "Real")]
    [Theory, CombinatorialData]
    public async Task NativeFrenchSpeakerMeetsBeginnerSpokenRequirement(
        [CombinatorialValues(Channel.API)] Channel channel)
    {
        await harness.For(ExternalSystems.Real).Through(channel)
            .Given().Posting().WithLanguageRequirements(frenchSpeaking: "Beginner").PublishedTo()
            .When().ApplyToPosting().WithResume(Resumes.SingleColumn()
                .AddSection("Langues", "Français parlé : Langue maternelle")
                .As(ResumeFormat.Docx))
            .Then().ShouldSucceed()
                .And().ApplicationForPosting("posting")
                    .EventuallyShowsLanguageRequirementMetBy("French", "Spoken", "Beginner", 0);
    }

    [Trait("Category", "Acceptance")]
    [Trait("ExternalSystems", "Real")]
    [Theory, CombinatorialData]
    public async Task EachRequestedLanguageSkillHasExactlyOneAssessment(
        [CombinatorialValues(Channel.API)] Channel channel)
    {
        await harness.For(ExternalSystems.Real).Through(channel)
            .Given().Posting().WithLanguageRequirements(
                frenchSpeaking: "Advanced", frenchWriting: "Intermediate",
                englishSpeaking: "Intermediate", englishWriting: "Advanced").PublishedTo()
            .When().ApplyToPosting().WithResume(Resumes.SingleColumn()
                .AddSection("Languages",
                    "French: spoken Advanced, written Advanced\nEnglish: spoken Advanced, written Advanced")
                .As(ResumeFormat.Docx))
            .Then().ShouldSucceed()
                .And().ApplicationForPosting("posting")
                    .EventuallyHasLanguageAssessmentsFor(
                        ("French", "Spoken", "Advanced"), ("French", "Written", "Intermediate"),
                        ("English", "Spoken", "Intermediate"), ("English", "Written", "Advanced"));
    }

    [Trait("Category", "Acceptance")]
    [Trait("ExternalSystems", "Real")]
    [Theory, CombinatorialData]
    public async Task LanguageWithoutStatedProficiencyDoesNotMeetTheRequirement(
        [CombinatorialValues(Channel.API)] Channel channel,
        [CombinatorialValues(ResumeFormat.Docx)] ResumeFormat format)
    {
        await harness.For(ExternalSystems.Real).Through(channel)
            .Given().Posting().WithLanguageRequirements(frenchSpeaking: "Advanced").PublishedTo()
            .When().ApplyToPosting().WithResume(Resumes.SingleColumn()
                .AddSection("Languages", "French (spoken)")
                .As(format))
            .Then().ShouldSucceed()
                .And().ApplicationForPosting("posting")
                    .EventuallyIsInReviewGroup("Disqualified")
                    .EventuallyShowsLanguageRequirementConfidenceAtLeast("French", "Spoken", 0.85);
    }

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
    public async Task ARecruitedCandidateWithOneEducationDateShowsItAsTheEndDate(
        [CombinatorialValues(Channel.API)] Channel channel)
    {
        await harness.For(ExternalSystems.Real).Through(channel)
            .Given().Posting().PublishedTo()
            .When().ApplyToPosting().WithResume(Resumes.SingleColumn()
                .AddSection("Formation", "Collège François-Xavier Garneau\nSoins infirmiers\n2021")
                .As(ResumeFormat.Docx))
            .Then().ShouldSucceed()
                .And().ApplicationForPosting("posting")
                    .EventuallyHasExtractedEducation(("Collège François-Xavier Garneau", "Soins infirmiers", null, "2021"));
    }

    [Trait("Category", "Acceptance")]
    [Trait("ExternalSystems", "Real")]
    [Theory, CombinatorialData]
    public async Task ARecruitedCandidateWithAnEducationDateRangeShowsBothDates(
        [CombinatorialValues(Channel.API)] Channel channel)
    {
        await harness.For(ExternalSystems.Real).Through(channel)
            .Given().Posting().PublishedTo()
            .When().ApplyToPosting().WithResume(Resumes.SingleColumn()
                .AddSection("Formation", "Collège François-Xavier Garneau\nSoins infirmiers\n2018 - 2021")
                .As(ResumeFormat.Docx))
            .Then().ShouldSucceed()
                .And().ApplicationForPosting("posting")
                    .EventuallyHasExtractedEducation(("Collège François-Xavier Garneau", "Soins infirmiers", "2018", "2021"));
    }

    [Trait("Category", "Acceptance")]
    [Trait("ExternalSystems", "Real")]
    [Theory, CombinatorialData]
    public async Task ARecruitedCandidateWithOngoingEducationShowsTheDateRange(
        [CombinatorialValues(Channel.API)] Channel channel)
    {
        await harness.For(ExternalSystems.Real).Through(channel)
            .Given().Posting().PublishedTo()
            .When().ApplyToPosting().WithResume(Resumes.SingleColumn()
                .AddSection("Formation", "Université Laval\nBaccalauréat en sciences infirmières\n2021 - maintenant")
                .As(ResumeFormat.Docx))
            .Then().ShouldSucceed()
                .And().ApplicationForPosting("posting")
                    .EventuallyHasExtractedEducation(
                        ("Université Laval", "Baccalauréat en sciences infirmières", "2021", "maintenant"));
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
    public async Task CandidatesWithNursingScienceBachelorsQualifyForNursingDecRequirement(
        [CombinatorialValues(Channel.API)] Channel channel,
        [CombinatorialValues(ResumeFormat.Docx)] ResumeFormat format)
    {
        const string qualification = "Baccalauréat en sciences infirmières";
        await harness.For(ExternalSystems.Real).Through(channel)
            .Given().Posting().WithRequiredEducation("DEC en soins infirmiers").PublishedTo()
            .When().ApplyToPosting().WithResume(Resumes.SingleColumn()
                .AddSection("Formation", qualification)
                .As(format))
            .Then().ShouldSucceed()
                .And().ApplicationForPosting("posting")
                    .EventuallyQualifiesWithEducationEvidenceFrom(qualification);
    }

    [Trait("Category", "Acceptance")]
    [Trait("ExternalSystems", "Real")]
    [Theory, CombinatorialData]
    public async Task CandidatesWithMultipleDegreesIncludingNursingQualifyForNursingDecRequirement(
        [CombinatorialValues(Channel.API)] Channel channel,
        [CombinatorialValues(ResumeFormat.Docx)] ResumeFormat format)
    {
        const string qualification = "Baccalauréat en sciences infirmières";
        await harness.For(ExternalSystems.Real).Through(channel)
            .Given().Posting().WithRequiredEducation("DEC en Soins infirmiers").PublishedTo()
            .When().ApplyToPosting().WithResume(Resumes.SingleColumn()
                .AddSection("Formation",
                    "Université Fédérale de Bahia, Brésil\nMaîtrise en Santé communautaire\nNovembre 2014\n\n" +
                    $"Université Fédérale de Bahia, Brésil\n{qualification}\nDécembre 2004")
                .As(format))
            .Then().ShouldSucceed()
                .And().ApplicationForPosting("posting")
                    .EventuallyHasExtractedEducation(
                        ("Université Fédérale de Bahia, Brésil", "Maîtrise en Santé communautaire", null, "Novembre 2014"),
                        ("Université Fédérale de Bahia, Brésil", qualification, null, "Décembre 2004"))
                    .EventuallyQualifiesWithEducationEvidenceFrom(qualification);
    }

    [Trait("Category", "Acceptance")]
    [Trait("ExternalSystems", "Real")]
    [Theory, CombinatorialData]
    public async Task CandidatesWithMultipleUnrelatedDegreesDoNotMeetNursingRequirement(
        [CombinatorialValues(Channel.API)] Channel channel,
        [CombinatorialValues(ResumeFormat.Docx)] ResumeFormat format)
    {
        await harness.For(ExternalSystems.Real).Through(channel)
            .Given().Posting().WithRequiredEducation("DEC en soins infirmiers").PublishedTo()
            .When().ApplyToPosting().WithResume(Resumes.SingleColumn()
                .AddSection("Formation", "Maîtrise en physique\nBaccalauréat en informatique")
                .As(format))
            .Then().ShouldSucceed()
                .And().ApplicationForPosting("posting")
                    .EventuallyHasExtractedEducation(
                        (null, "Maîtrise en physique", null, null),
                        (null, "Baccalauréat en informatique", null, null))
                    .EventuallyIsDisqualified();
    }

    [Trait("Category", "Acceptance")]
    [Trait("ExternalSystems", "Real")]
    [Theory, CombinatorialData]
    public async Task CandidatesWithEquivalentNursingProgramNamesQualifyForNursingDecRequirement(
        [CombinatorialValues(Channel.API)] Channel channel,
        [CombinatorialValues(ResumeFormat.Docx)] ResumeFormat format)
    {
        const string qualification = "DEC en techniques infirmières";
        await harness.For(ExternalSystems.Real).Through(channel)
            .Given().Posting().WithRequiredEducation("DEC en soins infirmiers").PublishedTo()
            .When().ApplyToPosting().WithResume(Resumes.SingleColumn()
                .AddSection("Formation", qualification)
                .As(format))
            .Then().ShouldSucceed()
                .And().ApplicationForPosting("posting")
                    .EventuallyQualifiesWithEducationEvidenceFrom(qualification);
    }

    [Trait("Category", "Acceptance")]
    [Trait("ExternalSystems", "Real")]
    [Theory, CombinatorialData]
    public async Task CandidatesWithDatedEquivalentNursingDiplomasQualifyWithoutLanguageRequirements(
        [CombinatorialValues(Channel.API)] Channel channel,
        [CombinatorialValues(ResumeFormat.Docx)] ResumeFormat format)
    {
        const string qualification = "DEC en techniques infirmières";
        await harness.For(ExternalSystems.Real).Through(channel)
            .Given().Posting().WithRequiredEducation("DEC en Soins infirmiers").PublishedTo()
            .When().ApplyToPosting().WithResume(Resumes.SingleColumn()
                .AddSection("Formation", $"Cégep François-Xavier-Garneau\n{qualification}\nMai 1989")
                .AddSection("Langues", "Français parlé")
                .As(format))
            .Then().ShouldSucceed()
                .And().ApplicationForPosting("posting")
                    .EventuallyQualifiesWithEducationEvidenceFrom(qualification);
    }

    [Trait("Category", "Acceptance")]
    [Trait("ExternalSystems", "Real")]
    [Theory, CombinatorialData]
    public async Task CandidatesWithNursingEducationAtQuebecCollegeQualifyForDecRequirement(
        [CombinatorialValues(Channel.API)] Channel channel,
        [CombinatorialValues(ResumeFormat.Docx)] ResumeFormat format)
    {
        await harness.For(ExternalSystems.Real).Through(channel)
            .Given().Posting().WithRequiredEducation("DEC en soins infirmiers").PublishedTo()
            .When().ApplyToPosting().WithResume(Resumes.SingleColumn()
                .AddSection("Formation", "Soins infirmiers\nCollège François-Xavier Garneau")
                .As(format))
            .Then().ShouldSucceed()
                .And().ApplicationForPosting("posting")
                    .EventuallyQualifies();
    }

    [Trait("Category", "Acceptance")]
    [Trait("ExternalSystems", "Real")]
    [Theory, CombinatorialData]
    public async Task CandidatesWithCollegeNursingAndSecondaryEducationQualifyForNursingDecRequirement(
        [CombinatorialValues(Channel.API)] Channel channel,
        [CombinatorialValues(ResumeFormat.Docx)] ResumeFormat format)
    {
        const string qualification = "Soins infirmiers";
        await harness.For(ExternalSystems.Real).Through(channel)
            .Given().Posting().WithRequiredEducation("DEC en Soins infirmiers").PublishedTo()
            .When().ApplyToPosting().WithResume(Resumes.SingleColumn()
                .AddSection("Formation",
                    $"Collège François-Xavier Garneau\n{qualification}\n2021\n\n" +
                    "École secondaire Donnacona\ndiplôme d'études secondaires\n2017")
                .As(format))
            .Then().ShouldSucceed()
                .And().ApplicationForPosting("posting")
                    .EventuallyHasExtractedEducation(
                        ("Collège François-Xavier Garneau", qualification, null, "2021"),
                        ("École secondaire Donnacona", "diplôme d'études secondaires", null, "2017"))
                    .EventuallyQualifiesWithEducationEvidenceFrom(qualification);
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
    public async Task CandidatesWithHigherEducationInAnUnrelatedFieldAreDisqualified(
        [CombinatorialValues(Channel.API)] Channel channel,
        [CombinatorialValues(ResumeFormat.Docx)] ResumeFormat format)
    {
        await harness.For(ExternalSystems.Real).Through(channel)
            .Given().Posting().WithRequiredEducation("DEC en soins infirmiers").PublishedTo()
            .When().ApplyToPosting().WithResume(Resumes.SingleColumn()
                .AddSection("Formation", "Baccalauréat en informatique")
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
