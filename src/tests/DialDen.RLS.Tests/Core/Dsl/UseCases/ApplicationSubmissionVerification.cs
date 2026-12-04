using System.Globalization;
using System.Diagnostics;
using DialDen.RLS.Tests.Core.Drivers.RLS;
using DialDen.RLS.Tests.Core.Drivers.RLS.Dtos;
using Shouldly;

namespace DialDen.RLS.Tests.Core.Dsl.UseCases;

public sealed class ApplicationSubmissionVerification(
    VoidValue response, UseCaseContext context, IRLSDriver driver,
    int postingId, string email, byte[] resume) : ResponseVerification<VoidValue>(response, context)
{
    public Task EventuallyQualifies(ApplicationResponse application) => EventuallyIsInReviewGroup(application, "Qualified");

    public async Task EventuallyQualifiesWithEducationEvidenceFrom(ApplicationResponse application, string qualification)
    {
        var current = await WaitForEducationAssessment(application);
        current.ReviewGroup.ShouldBe("Qualified",
            $"Assessment: {current.EducationAssessment}; extracted education: {string.Join("; ", current.ExtractedEducation ?? [])}");
        var evidence = current.EducationAssessment.ShouldNotBeNull().Evidence;
        evidence.ShouldNotBeNullOrWhiteSpace();
        qualification.ShouldContain(evidence, Case.Sensitive);
    }

    public async Task EventuallyIsDisqualified(ApplicationResponse application)
    {
        var current = await WaitForEducationAssessment(application);
        current.ReviewGroup.ShouldBe("Disqualified");
    }

    private async Task<ApplicationResponse> WaitForEducationAssessment(ApplicationResponse application)
    {
        var elapsed = Stopwatch.StartNew();
        var timeout = TimeSpan.FromMinutes(12);
        while (true)
        {
            var result = await driver.ListApplications(postingId);
            result.IsSuccess.ShouldBeTrue(result.IsFailure ? result.Error.ToString() : null);
            var current = result.Value.Single(item => item.Id == application.Id);
            if (current.ReviewGroup is "Qualified" or "Verify" or "Disqualified"
                or "ComparisonFailed"
                || current.ExtractionStatus == "Failed" || elapsed.Elapsed >= timeout)
                return current;
            await Task.Delay(TimeSpan.FromSeconds(1));
        }
    }

    public async Task EventuallyIsInReviewGroup(ApplicationResponse application, string group)
    {
        var current = await WaitForReviewGroup(application, group);
        current.ReviewGroup.ShouldBe(group);
    }

    private async Task<ApplicationResponse> WaitForReviewGroup(ApplicationResponse application, string group)
    {
        var elapsed = Stopwatch.StartNew();
        var timeout = TimeSpan.FromMinutes(12);
        while (true)
        {
            var result = await driver.ListApplications(postingId);
            result.IsSuccess.ShouldBeTrue(result.IsFailure ? result.Error.ToString() : null);
            var current = result.Value.Single(item => item.Id == application.Id);
            if (current.ReviewGroup == group)
                return current;
            if (current.ReviewGroup is "Qualified" or "Verify" or "Disqualified"
                or "ComparisonFailed" or "ExtractionFailed"
                || current.ExtractionStatus == "Failed"
                || elapsed.Elapsed >= timeout)
                return current;
            await Task.Delay(TimeSpan.FromSeconds(1));
        }
    }

    public async Task EventuallyShowsLanguageRequirementMetBy(
        ApplicationResponse application, string language, string skill, string proficiency, int entryIndex)
    {
        var current = await WaitForEducationAssessment(application);
        var assessment = current.LanguageAssessments.ShouldNotBeNull()
            .Single(item => item.Language == language && item.Skill == skill);
        assessment.RequiredProficiency.ShouldBe(proficiency);
        assessment.Met.ShouldBe(true,
            $"Assessment: {assessment}; extracted languages: {string.Join("; ", current.ExtractedLanguages ?? [])}");
        assessment.Evidence.ShouldBeNull();
        assessment.EvidenceIndexes.ShouldContain(entryIndex);
    }

    public async Task EventuallyShowsEducationRequirementMetBy(ApplicationResponse application, int entryIndex)
    {
        var current = await WaitForEducationAssessment(application);
        current.EducationAssessment.ShouldNotBeNull().EvidenceEntry.ShouldBe(entryIndex);
    }

    public async Task EventuallyHasLanguageAssessmentsFor(
        ApplicationResponse application, (string Language, string Skill, string Proficiency)[] requirements)
    {
        var current = await WaitForEducationAssessment(application);
        current.LanguageAssessments.ShouldNotBeNull()
            .Select(item => (item.Language, item.Skill, item.RequiredProficiency))
            .OrderBy(item => item.Language).ThenBy(item => item.Skill).ToArray()
            .ShouldBe(requirements.OrderBy(item => item.Language).ThenBy(item => item.Skill).ToArray());
    }

    public async Task EventuallyShowsLanguageRequirementUnmetWithoutResumeEntry(
        ApplicationResponse application, string language, string skill)
    {
        var current = await WaitForEducationAssessment(application);
        var assessment = current.LanguageAssessments.ShouldNotBeNull()
            .Single(item => item.Language == language && item.Skill == skill);
        assessment.Met.ShouldBe(false);
        assessment.Evidence.ShouldBeNull();
        assessment.EvidenceIndexes.ShouldBeEmpty();
        assessment.ReviewGroup.ShouldBe("Disqualified");
    }

    public async Task EventuallyShowsLanguageRequirementConfidenceAtLeast(
        ApplicationResponse application, string language, string skill, double minimumConfidence)
    {
        var current = await WaitForEducationAssessment(application);
        current.LanguageAssessments.ShouldNotBeNull()
            .Single(item => item.Language == language && item.Skill == skill)
            .Confidence.ShouldBeGreaterThanOrEqualTo(minimumConfidence);
    }

    public async Task EventuallyShowsEducationRequirementUnmetWithoutEvidence(ApplicationResponse application)
    {
        var current = await WaitForEducationAssessment(application);
        var assessment = current.EducationAssessment.ShouldNotBeNull();
        assessment.OriginalMet.ShouldBe(false);
        assessment.Confidence.ShouldBe(0);
        assessment.Evidence.ShouldBeNull();
        assessment.EvidenceEntry.ShouldBeNull();
        current.ReviewGroup.ShouldBe("Disqualified");
    }

    public async Task EventuallyShowsUnmetEducationRequirement(ApplicationResponse application, string requirement)
    {
        var current = await WaitForEducationAssessment(application);
        current.UnmetRequirements.ShouldNotBeNull().Education.ShouldBe(requirement);
    }

    public async Task EventuallyShowsUnmetLanguageRequirement(
        ApplicationResponse application, string language, string skill, string proficiency)
    {
        var current = await WaitForEducationAssessment(application);
        current.UnmetRequirements.ShouldNotBeNull().Languages.ShouldContain(new UnmetLanguageRequirement(language, skill, proficiency));
    }

    public async Task EventuallyHasFailedExtraction(ApplicationResponse application)
    {
        var elapsed = Stopwatch.StartNew();
        while (true)
        {
            var result = await driver.ListApplications(postingId);
            result.IsSuccess.ShouldBeTrue(result.IsFailure ? result.Error.ToString() : null);
            var current = result.Value.Single(item => item.Id == application.Id);
            if (current.ExtractionStatus != "Pending" || elapsed.Elapsed >= TimeSpan.FromSeconds(30))
            {
                current.ExtractionStatus.ShouldBe("Failed");
                return;
            }
            await Task.Delay(TimeSpan.FromMilliseconds(250));
        }
    }

    public async Task EventuallyHasFailedExtractionWithoutExtractedInformation(ApplicationResponse application)
    {
        await EventuallyHasFailedExtraction(application);
        var result = await driver.ListApplications(postingId);
        result.IsSuccess.ShouldBeTrue(result.IsFailure ? result.Error.ToString() : null);
        var current = result.Value.Single(item => item.Id == application.Id);
        current.ExtractedContacts.ShouldBeNull();
        current.ExtractedEducation.ShouldBeNull();
    }

    public async Task EventuallyHasExtractedContactInformation(
        ApplicationResponse application, ExtractedContactInformation expected)
    {
        var timeout = TimeSpan.FromSeconds(30);
        var elapsed = Stopwatch.StartNew();
        while (true)
        {
            var result = await driver.ListApplications(postingId);
            result.IsSuccess.ShouldBeTrue(result.IsFailure ? result.Error.ToString() : null);
            var current = result.Value.Single(item => item.Id == application.Id);
            if (current.ExtractionStatus == "Completed" || elapsed.Elapsed >= timeout)
            {
                current.ExtractionStatus.ShouldBe("Completed");
                current.ExtractedContacts.ShouldBe(expected);
                return;
            }
            if (current.ExtractionStatus == "Failed")
                throw new ShouldAssertException("Resume information extraction failed instead of completing.");
            await Task.Delay(TimeSpan.FromMilliseconds(250));
        }
    }

    public async Task EventuallyHasExtractedNameAndEmail(
        ApplicationResponse application, string name, string email)
    {
        var elapsed = Stopwatch.StartNew();
        while (true)
        {
            var result = await driver.ListApplications(postingId);
            result.IsSuccess.ShouldBeTrue(result.IsFailure ? result.Error.ToString() : null);
            var current = result.Value.Single(item => item.Id == application.Id);
            if (current.ExtractionStatus == "Completed" || elapsed.Elapsed >= TimeSpan.FromMinutes(6))
            {
                current.ExtractionStatus.ShouldBe("Completed");
                var contacts = current.ExtractedContacts.ShouldNotBeNull();
                contacts.Name.ShouldBe(name);
                contacts.Email.ShouldBe(email);
                return;
            }
            if (current.ExtractionStatus == "Failed")
                throw new ShouldAssertException("Resume information extraction failed instead of completing.");
            await Task.Delay(TimeSpan.FromSeconds(1));
        }
    }

    public async Task EventuallyHasExtractedEducation(
        ApplicationResponse application, IReadOnlyList<ExtractedEducation> expected)
    {
        var elapsed = Stopwatch.StartNew();
        while (true)
        {
            var result = await driver.ListApplications(postingId);
            result.IsSuccess.ShouldBeTrue(result.IsFailure ? result.Error.ToString() : null);
            var current = result.Value.Single(item => item.Id == application.Id);
            if (current.ExtractionStatus == "Completed" || elapsed.Elapsed >= TimeSpan.FromSeconds(30))
            {
                current.ExtractionStatus.ShouldBe("Completed");
                current.ExtractedEducation.ShouldNotBeNull().ShouldBe(expected);
                return;
            }
            if (current.ExtractionStatus == "Failed")
                throw new ShouldAssertException("Resume information extraction failed instead of completing.");
            await Task.Delay(TimeSpan.FromMilliseconds(250));
        }
    }

    public async Task EventuallyHasExtractedLanguages(
        ApplicationResponse application, IReadOnlyList<ExtractedLanguage> expected)
    {
        var elapsed = Stopwatch.StartNew();
        while (true)
        {
            var result = await driver.ListApplications(postingId);
            result.IsSuccess.ShouldBeTrue(result.IsFailure ? result.Error.ToString() : null);
            var current = result.Value.Single(item => item.Id == application.Id);
            if (current.ExtractionStatus == "Completed" || elapsed.Elapsed >= TimeSpan.FromSeconds(30))
            {
                current.ExtractionStatus.ShouldBe("Completed");
                current.ExtractedLanguages.ShouldNotBeNull().ShouldBe(expected);
                return;
            }
            if (current.ExtractionStatus == "Failed")
                throw new ShouldAssertException("Resume information extraction failed instead of completing.");
            await Task.Delay(TimeSpan.FromMilliseconds(250));
        }
    }

    public async Task<ApplicationResponse> FindForPosting(string idAlias)
    {
        var id = ResolvePostingId(idAlias);
        id.ShouldBe(postingId);
        var result = await driver.ListApplications(id);
        result.IsSuccess.ShouldBeTrue(result.IsFailure ? result.Error.ToString() : null);
        var matches = result.Value.Where(application => application.Email == email).ToArray();
        matches.ShouldNotBeEmpty();
        return matches[^1];
    }

    public async Task HasSubmittedResume(ApplicationResponse application)
    {
        var result = await driver.DownloadResume(postingId, application.Id);
        result.IsSuccess.ShouldBeTrue(result.IsFailure ? result.Error.ToString() : null);
        result.Value.ShouldBe(resume);
    }

    public async Task IsNotListedForPosting(string idAlias)
    {
        var id = ResolvePostingId(idAlias);
        id.ShouldNotBe(postingId);
        var result = await driver.ListApplications(id);
        result.IsSuccess.ShouldBeTrue(result.IsFailure ? result.Error.ToString() : null);
        result.Value.Any(application => application.Email == email).ShouldBeFalse();
    }

    public async Task HasApplicationCountForEmail(int count)
    {
        var result = await driver.ListApplications(postingId);
        result.IsSuccess.ShouldBeTrue(result.IsFailure ? result.Error.ToString() : null);
        result.Value.Count(application => application.Email == email).ShouldBe(count);
    }

    private int ResolvePostingId(string idAlias)
    {
        if (!int.TryParse(Context.GetResultValue(idAlias), NumberStyles.Integer,
                CultureInfo.InvariantCulture, out var id))
        {
            throw new InvalidOperationException($"Posting ID alias '{idAlias}' did not resolve to an integer ID.");
        }
        return id;
    }
}
