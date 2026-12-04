using System.Globalization;
using DialDen.RLS.Tests.Core.Drivers.RLS.Dtos;
using Microsoft.Playwright;

namespace DialDen.RLS.Tests.Core.Clients.UI.Pages;

public sealed class ApplicantsPage(IPage page)
{
    public async Task<Result<VoidValue, SystemError>> ReviewLanguage(
        int applicationId, string language, string skill, bool? overrideMet, string note)
    {
        var review = page.Locator($"[data-application-id='{applicationId}']")
            .Locator($"[data-language-review='{language}-{skill}']");
        await review.GetByTestId("review-decision-action").WaitForAsync(new() { Timeout = 5000 });
        var noteField = review.GetByTestId("language-review-note");
        await review.GetByTestId("language-review-requirement").ClickAsync(new() { Timeout = 5000 });
        if (await noteField.IsVisibleAsync())
            return Result.Failure<SystemError>(SystemError.Of("Assessment details opened without using the decision action."));
        await review.GetByTestId("review-decision-action").ClickAsync(new() { Timeout = 5000 });
        await noteField.WaitForAsync(new() { Timeout = 5000 });
        await review.GetByTestId("language-review-note").FillAsync(note);
        await review.GetByTestId(overrideMet switch
        {
            true => "language-review-met",
            false => "language-review-not-met",
            null => "language-review-reset"
        }).ClickAsync();
        var saved = review.GetByTestId("language-review-saved");
        var error = review.GetByTestId("language-review-error");
        await saved.Or(error).First.WaitForAsync();
        return await saved.IsVisibleAsync()
            ? Result.Success<SystemError>()
            : Result.Failure<SystemError>(SystemError.Of(await error.InnerTextAsync()));
    }

    public async Task<Result<ComparisonResponse, SystemError>> CompareCandidates(IReadOnlyList<int> applicationIds)
    {
        foreach (var id in applicationIds)
            await page.Locator($"[data-application-id='{id}']").GetByRole(AriaRole.Checkbox).CheckAsync();
        await page.GetByTestId("compare-candidates").ClickAsync();
        var requirement = await page.GetByTestId("comparison-requirement").InnerTextAsync();
        var candidates = new List<CandidateComparison>();
        foreach (var id in applicationIds)
        {
            var column = page.Locator($"[data-comparison-id='{id}']");
            var name = await column.GetByTestId("comparison-name").InnerTextAsync();
            var cell = page.Locator($"[data-comparison-evidence-id='{id}']");
            if (await cell.GetByTestId("education-review-met").CountAsync() > 0
                || await cell.GetByTestId("education-review-note").CountAsync() > 0)
                return Result<ComparisonResponse, SystemError>.Failure(
                    SystemError.Of("The comparison screen exposes decision-changing controls."));
            await cell.GetByTestId("comparison-view-evidence").ClickAsync();
            var evidence = await cell.Locator("blockquote").CountAsync() == 0
                ? null : await cell.Locator("blockquote").InnerTextAsync();
            var languageAssessments = new List<CandidateLanguageComparison>();
            foreach (var languageCell in await page.Locator($"[data-comparison-language-id='{id}']").AllAsync())
            {
                var assessment = languageCell.Locator("[data-language-review]");
                if (await assessment.GetByTestId("language-review-met").CountAsync() > 0
                    || await assessment.GetByTestId("language-review-note").CountAsync() > 0)
                    return Result<ComparisonResponse, SystemError>.Failure(
                        SystemError.Of("The comparison screen exposes decision-changing language controls."));
                await assessment.GetByTestId("comparison-view-evidence").ClickAsync();
                languageAssessments.Add(new(
                    await assessment.GetAttributeAsync("data-language") ?? "",
                    await assessment.GetAttributeAsync("data-skill") ?? "",
                    await assessment.GetAttributeAsync("data-proficiency") ?? "",
                    await assessment.GetAttributeAsync("data-review-group") ?? ""));
            }
            candidates.Add(new(name, evidence, languageAssessments));
        }
        return Result<ComparisonResponse, SystemError>.Success(new(requirement, candidates));
    }

    public async Task<Result<VoidValue, SystemError>> ReviewEducation(int applicationId, bool? overrideMet, string note)
    {
        var item = page.Locator($"[data-application-id='{applicationId}']");
        var review = item.GetByTestId("education-review-details");
        await review.GetByTestId("review-decision-action").WaitForAsync(new() { Timeout = 5000 });
        var noteField = item.GetByTestId("education-review-note");
        await review.GetByTestId("education-review-requirement").ClickAsync();
        if (await noteField.IsVisibleAsync())
            return Result.Failure<SystemError>(SystemError.Of("Assessment details opened without using the decision action."));
        await review.GetByTestId("review-decision-action").ClickAsync();
        await noteField.WaitForAsync();
        await item.GetByTestId("education-review-note").FillAsync(note);
        await item.GetByTestId(overrideMet switch
        {
            true => "education-review-met",
            false => "education-review-not-met",
            null => "education-review-reset"
        }).ClickAsync();
        var saved = item.GetByTestId("education-review-saved");
        var error = item.GetByTestId("education-review-error");
        await saved.Or(error).First.WaitForAsync();
        return await saved.IsVisibleAsync()
            ? Result.Success<SystemError>()
            : Result.Failure<SystemError>(SystemError.Of(await error.InnerTextAsync()));
    }

    public async Task<Result<IReadOnlyList<ApplicationResponse>, SystemError>> ObserveApplications(
        Func<IReadOnlyList<ApplicationResponse>, bool> isExpected, TimeSpan timeout)
    {
        var elapsed = System.Diagnostics.Stopwatch.StartNew();
        while (true)
        {
            var result = await ReadApplications();
            if (result.IsFailure || isExpected(result.Value) || elapsed.Elapsed >= timeout)
                return result;
            await Task.Delay(TimeSpan.FromMilliseconds(250));
        }
    }

    public async Task<Result<IReadOnlyList<ApplicationResponse>, SystemError>> ReadApplications()
    {
        var list = page.GetByTestId("applications");
        var error = page.GetByRole(AriaRole.Alert);
        await list.Or(error).First.WaitForAsync();
        if (!await list.IsVisibleAsync())
        {
            return Result<IReadOnlyList<ApplicationResponse>, SystemError>.Failure(
                SystemError.Of(await error.InnerTextAsync()));
        }

        var applications = new List<ApplicationResponse>();
        foreach (var item in await list.Locator("[data-application-id]").AllAsync())
        {
            var details = item.GetByTestId("applicant-details");
            if (await details.GetAttributeAsync("open") is null)
                await details.Locator("summary").First.ClickAsync();
            var id = int.Parse(await item.GetAttributeAsync("data-application-id")
                ?? throw new InvalidOperationException("The application has no identifier."),
                CultureInfo.InvariantCulture);
            var displayedSource = await item.GetByTestId("application-source").InnerTextAsync();
            var source = displayedSource switch
            {
                "Site Web du client" => "Client website",
                "Client website" => "Client website",
                _ => displayedSource
            };
            var extraction = item.GetByTestId("application-extraction-status");
            var extractionStatus = await extraction.CountAsync() == 0
                ? null
                : (await extraction.InnerTextAsync()).Trim() switch
                {
                    "Extracting information\u2026" or "Extraction des informations\u2026" => "AwaitingExtraction",
                    "Information extracted" or "Informations extraites" => "Ready",
                    "Information extraction failed" or "Échec de l'extraction des informations" => "ExtractionFailed",
                    var displayedStatus => displayedStatus
                };
            var contacts = item.GetByTestId("application-extracted-contacts");
            var extractedContacts = await contacts.CountAsync() == 0
                ? null
                : new ExtractedContactInformation(
                    await ReadContact(contacts, "extracted-name"),
                    await ReadContact(contacts, "extracted-email"),
                    await ReadContact(contacts, "extracted-phone-number"),
                    await ReadContact(contacts, "extracted-postal-address"),
                    await ReadContact(contacts, "extracted-linkedin-url"));
            var education = item.GetByTestId("application-extracted-education");
            List<ExtractedEducation>? extractedEducation = null;
            int? educationEvidenceEntry = null;
            if (await education.CountAsync() != 0)
            {
                extractedEducation = [];
                foreach (var entry in await education.GetByTestId("extracted-education-entry").AllAsync())
                {
                    if (await entry.GetByTestId("education-criterion-match").CountAsync() > 0)
                        educationEvidenceEntry = extractedEducation.Count;
                    extractedEducation.Add(new ExtractedEducation(
                        await ReadContact(entry, "education-institution"),
                        await ReadContact(entry, "education-qualification"),
                        await ReadContact(entry, "education-start-date"),
                        await ReadContact(entry, "education-end-date")));
                }
            }
            var languages = item.GetByTestId("application-extracted-languages");
            List<ExtractedLanguage>? extractedLanguages = null;
            List<LanguageCriterionAssessment> languageAssessments = [];
            if (await languages.CountAsync() != 0)
            {
                extractedLanguages = [];
                foreach (var entry in await languages.GetByTestId("extracted-language-entry").AllAsync())
                {
                    var entryIndex = extractedLanguages.Count;
                    foreach (var match in await entry.GetByTestId("language-criterion-match").AllAsync())
                    {
                        languageAssessments.Add(new(
                            await match.GetAttributeAsync("data-language") ?? "",
                            await match.GetAttributeAsync("data-skill") ?? "",
                            await match.GetAttributeAsync("data-proficiency") ?? "",
                            true,
                            double.Parse(await match.GetAttributeAsync("data-confidence") ?? "0", CultureInfo.InvariantCulture),
                            await match.GetAttributeAsync("data-evidence"), [entryIndex], null, "", "Qualified"));
                    }
                    var language = await ReadContact(entry, "language-name")
                        ?? throw new InvalidOperationException("An extracted language has no name.");
                    var proficiency = await ReadContact(entry, "language-proficiency");
                    var skill = await ReadContact(entry, "language-skill");
                    extractedLanguages.Add(new(language switch
                    {
                        "Anglais" => "English",
                        "Français" => "French",
                        _ => language
                    }, proficiency switch
                    {
                        "Débutant" => "Beginner",
                        "Intermédiaire" => "Intermediate",
                        "Avancé" => "Advanced",
                        _ => proficiency
                    }, skill switch
                    {
                        "Parlé" => "Spoken",
                        "Écrit" => "Written",
                        _ => skill
                    }, await ReadContact(entry, "language-original-proficiency")));
                }
            }
            var confidenceText = await item.GetAttributeAsync("data-education-confidence");
            var displayedLanguageAssessments = new List<LanguageCriterionAssessment>();
            foreach (var review in await item.Locator("[data-language-review]").AllAsync())
            {
                var language = await review.GetAttributeAsync("data-language") ?? "";
                var skill = await review.GetAttributeAsync("data-skill") ?? "";
                var evidenceIndexes = languageAssessments.Where(match => match.Language == language && match.Skill == skill)
                    .SelectMany(match => match.EvidenceIndexes).ToArray();
                displayedLanguageAssessments.Add(new(language, skill,
                    await review.GetAttributeAsync("data-proficiency") ?? "",
                    bool.TryParse(await review.GetAttributeAsync("data-original"), out var originalMet) ? originalMet : null,
                    double.Parse(await review.GetAttributeAsync("data-confidence") ?? "0", CultureInfo.InvariantCulture),
                    await review.GetAttributeAsync("data-evidence"),
                    evidenceIndexes,
                    bool.TryParse(await review.GetAttributeAsync("data-override"), out var overridden) ? overridden : null,
                    await review.GetAttributeAsync("data-note") ?? "",
                    await review.GetAttributeAsync("data-review-group") ?? "Verify"));
            }
            var assessment = confidenceText is null ? null : new EducationAssessment(
                bool.TryParse(await item.GetAttributeAsync("data-education-original"), out var original) ? original : null,
                double.Parse(confidenceText, CultureInfo.InvariantCulture),
                await item.GetAttributeAsync("data-education-evidence"),
                bool.TryParse(await item.GetAttributeAsync("data-education-override"), out var verdict) ? verdict : null,
                await item.GetAttributeAsync("data-education-note") ?? "", educationEvidenceEntry);
            var unmetEducation = assessment is { } educationAssessment
                && (educationAssessment.OverrideMet ?? educationAssessment.OriginalMet) is false
                ? await ReadContact(item, "education-review-requirement")
                : null;
            var unmetLanguages = displayedLanguageAssessments
                .Where(language => (language.OverrideMet ?? language.Met) is false)
                .Select(language => new UnmetLanguageRequirement(
                    language.Language, language.Skill, language.RequiredProficiency)).ToArray();
            applications.Add(new ApplicationResponse(
                id,
                await item.GetByTestId("application-name").InnerTextAsync(),
                await item.GetByTestId("application-email").InnerTextAsync(),
                source,
                await item.GetByTestId("application-referral").CountAsync() == 0
                    ? null : await item.GetByTestId("application-referral").InnerTextAsync(),
                extractionStatus, extractedContacts, extractedEducation,
                await item.GetAttributeAsync("data-review-group"), assessment,
                int.Parse(await item.GetAttributeAsync("data-review-version")
                    ?? throw new InvalidOperationException("The application has no review version."),
                    CultureInfo.InvariantCulture), extractedLanguages, displayedLanguageAssessments,
                new UnmetRequirements(unmetEducation, unmetLanguages)));
        }
        return Result<IReadOnlyList<ApplicationResponse>, SystemError>.Success(applications);
    }

    private static async Task<string?> ReadContact(ILocator contacts, string testId)
    {
        var field = contacts.GetByTestId(testId);
        return await field.CountAsync() == 0 ? null : (await field.InnerTextAsync()).Trim();
    }

    public async Task<Result<byte[], SystemError>> DownloadResume(int applicationId)
    {
        var item = page.GetByTestId("applications").Locator($"[data-application-id='{applicationId}']");
        var download = await page.RunAndWaitForDownloadAsync(
            () => item.GetByTestId("download-resume").ClickAsync());
        var failure = await download.FailureAsync();
        if (failure is not null)
        {
            return Result<byte[], SystemError>.Failure(SystemError.Of($"Downloading a resume failed: {failure}"));
        }
        await using var stream = await download.CreateReadStreamAsync();
        using var output = new MemoryStream();
        await stream.CopyToAsync(output);
        return Result<byte[], SystemError>.Success(output.ToArray());
    }
}
