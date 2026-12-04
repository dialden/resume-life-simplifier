using System.Runtime.CompilerServices;
using DialDen.RLS.Tests.Core.Drivers.RLS.Dtos;
using DialDen.RLS.Tests.Core.Dsl.UseCases;
using Shouldly;

namespace DialDen.RLS.Tests.Core.Dsl.Scenario.Then;

public sealed class ThenApplication<TResponse, TVerification>
    where TVerification : ResponseVerification<TResponse>
{
    private readonly ThenStage<TResponse, TVerification> _stage;
    private readonly string _postingIdAlias;
    private readonly List<Func<ApplicationSubmissionVerification, ApplicationResponse, Task>> _checks = [];

    internal ThenApplication(ThenStage<TResponse, TVerification> stage, string postingIdAlias)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(postingIdAlias);
        _stage = stage;
        _postingIdAlias = postingIdAlias;
    }

    public ThenApplication<TResponse, TVerification> HasName(string name)
    {
        _checks.Add((_, application) =>
        {
            application.Name.ShouldBe(name);
            return Task.CompletedTask;
        });
        return this;
    }

    public ThenApplication<TResponse, TVerification> EventuallyQualifies()
    {
        _checks.Add((submission, application) => submission.EventuallyQualifies(application));
        return this;
    }

    public ThenApplication<TResponse, TVerification> EventuallyIsDisqualified()
    {
        _checks.Add((submission, application) => submission.EventuallyIsDisqualified(application));
        return this;
    }

    public ThenApplication<TResponse, TVerification> EventuallyQualifiesWithEducationEvidenceFrom(string qualification)
    {
        _checks.Add((submission, application) =>
            submission.EventuallyQualifiesWithEducationEvidenceFrom(application, qualification));
        return this;
    }

    public ThenApplication<TResponse, TVerification> EventuallyIsInReviewGroup(string group)
    {
        _checks.Add((submission, application) => submission.EventuallyIsInReviewGroup(application, group));
        return this;
    }

    public ThenApplication<TResponse, TVerification> EventuallyShowsLanguageRequirementMetBy(
        string language, string skill, string proficiency, int entryIndex)
    {
        _checks.Add((submission, application) =>
            submission.EventuallyShowsLanguageRequirementMetBy(application, language, skill, proficiency, entryIndex));
        return this;
    }

    public ThenApplication<TResponse, TVerification> EventuallyShowsLanguageRequirementConfidenceAtLeast(
        string language, string skill, double minimumConfidence)
    {
        _checks.Add((submission, application) =>
            submission.EventuallyShowsLanguageRequirementConfidenceAtLeast(
                application, language, skill, minimumConfidence));
        return this;
    }

    public ThenApplication<TResponse, TVerification> EventuallyHasLanguageAssessmentsFor(
        params (string Language, string Skill, string Proficiency)[] requirements)
    {
        _checks.Add((submission, application) =>
            submission.EventuallyHasLanguageAssessmentsFor(application, requirements));
        return this;
    }

    public ThenApplication<TResponse, TVerification> EventuallyShowsEducationRequirementMetBy(int entryIndex)
    {
        _checks.Add((submission, application) => submission.EventuallyShowsEducationRequirementMetBy(application, entryIndex));
        return this;
    }

    public ThenApplication<TResponse, TVerification> EventuallyShowsLanguageRequirementUnmetWithoutResumeEntry(
        string language, string skill)
    {
        _checks.Add((submission, application) =>
            submission.EventuallyShowsLanguageRequirementUnmetWithoutResumeEntry(application, language, skill));
        return this;
    }

    public ThenApplication<TResponse, TVerification> EventuallyShowsEducationRequirementUnmetWithoutEvidence()
    {
        _checks.Add((submission, application) =>
            submission.EventuallyShowsEducationRequirementUnmetWithoutEvidence(application));
        return this;
    }

    public ThenApplication<TResponse, TVerification> EventuallyShowsUnmetEducationRequirement(string requirement)
    {
        _checks.Add((submission, application) => submission.EventuallyShowsUnmetEducationRequirement(application, requirement));
        return this;
    }

    public ThenApplication<TResponse, TVerification> EventuallyShowsUnmetLanguageRequirement(
        string language, string skill, string proficiency)
    {
        _checks.Add((submission, application) =>
            submission.EventuallyShowsUnmetLanguageRequirement(application, language, skill, proficiency));
        return this;
    }

    public ThenApplication<TResponse, TVerification> HasEmail(string email)
    {
        _checks.Add((_, application) =>
        {
            application.Email.ShouldBe(email);
            return Task.CompletedTask;
        });
        return this;
    }

    public ThenApplication<TResponse, TVerification> HasSource(string source)
    {
        _checks.Add((_, application) =>
        {
            application.Source.ShouldBe(source);
            return Task.CompletedTask;
        });
        return this;
    }

    public ThenApplication<TResponse, TVerification> HasSubmittedResume()
    {
        _checks.Add((submission, application) => submission.HasSubmittedResume(application));
        return this;
    }

    public ThenApplication<TResponse, TVerification> IsAwaitingInformationExtraction()
    {
        _checks.Add((_, application) =>
        {
            application.ExtractionStatus.ShouldBe("Pending");
            return Task.CompletedTask;
        });
        return this;
    }

    public ThenApplication<TResponse, TVerification> EventuallyHasFailedExtraction()
    {
        _checks.Add((submission, application) => submission.EventuallyHasFailedExtraction(application));
        return this;
    }

    public ThenApplication<TResponse, TVerification> EventuallyHasFailedExtractionWithoutExtractedInformation()
    {
        _checks.Add((submission, application) =>
            submission.EventuallyHasFailedExtractionWithoutExtractedInformation(application));
        return this;
    }

    public ThenApplication<TResponse, TVerification> EventuallyHasExtractedContactInformation(
        string? name = null, string? email = null, string? phoneNumber = null,
        string? postalAddress = null, string? linkedInUrl = null)
    {
        var expected = new ExtractedContactInformation(name, email, phoneNumber, postalAddress, linkedInUrl);
        _checks.Add((submission, application) =>
            submission.EventuallyHasExtractedContactInformation(application, expected));
        return this;
    }

    public ThenApplication<TResponse, TVerification> EventuallyHasExtractedNameAndEmail(string name, string email)
    {
        _checks.Add((submission, application) =>
            submission.EventuallyHasExtractedNameAndEmail(application, name, email));
        return this;
    }

    public ThenApplication<TResponse, TVerification> EventuallyHasExtractedEducation(
        params (string? Institution, string? Qualification, string? StartDate, string? EndDate)[] education)
    {
        var expected = education.Select(entry => new ExtractedEducation(
            entry.Institution, entry.Qualification, entry.StartDate, entry.EndDate)).ToArray();
        _checks.Add((submission, application) => submission.EventuallyHasExtractedEducation(application, expected));
        return this;
    }

    public ThenApplication<TResponse, TVerification> EventuallyHasExtractedLanguages(
        params (string Language, string? Proficiency)[] languages)
    {
        var expected = languages.Select(entry => new ExtractedLanguage(entry.Language, entry.Proficiency)).ToArray();
        _checks.Add((submission, application) => submission.EventuallyHasExtractedLanguages(application, expected));
        return this;
    }

    public ThenApplication<TResponse, TVerification> EventuallyHasLanguageDetails(
        params (string Language, string? Proficiency, string? Skill, string? OriginalProficiency)[] languages)
    {
        var expected = languages.Select(entry => new ExtractedLanguage(
            entry.Language, entry.Proficiency, entry.Skill, entry.OriginalProficiency)).ToArray();
        _checks.Add((submission, application) => submission.EventuallyHasExtractedLanguages(application, expected));
        return this;
    }

    public ThenApplication<TResponse, TVerification> WasReferredBy(string jobSiteId)
    {
        _checks.Add((_, application) =>
        {
            application.ReferralJobSiteId.ShouldBe(jobSiteId);
            return Task.CompletedTask;
        });
        return this;
    }

    public ThenApplication<TResponse, TVerification> WasNotReferredByAJobSite()
    {
        _checks.Add((_, application) =>
        {
            application.ReferralJobSiteId.ShouldBeNull();
            return Task.CompletedTask;
        });
        return this;
    }

    public ThenApplication<TResponse, TVerification> IsNotListedForPosting(string idAlias)
    {
        _checks.Add((submission, _) => submission.IsNotListedForPosting(idAlias));
        return this;
    }

    public ThenApplication<TResponse, TVerification> HasApplicationCountForEmail(int count)
    {
        _checks.Add((submission, _) => submission.HasApplicationCountForEmail(count));
        return this;
    }

    public TaskAwaiter GetAwaiter() => _stage.ExecuteAndDispose(Execute).GetAwaiter();

    private async Task Execute()
    {
        var execution = await _stage.GetExecutionResult();
        var outcome = execution.Result.ShouldSucceed();
        if (outcome is not ApplicationSubmissionVerification submission)
        {
            throw new InvalidOperationException("ApplicationForPosting() requires submitting an application.");
        }

        var application = await submission.FindForPosting(_postingIdAlias);
        foreach (var check in _checks)
        {
            await check(submission, application);
        }
    }
}
