using DialDen.RLS.Tests.Core.Drivers.RLS.Dtos;
using Microsoft.Playwright;
using System.Text.Json;

namespace DialDen.RLS.Tests.Core.Clients.UI.Pages;

public class CreatePostingPage : BasePage
{
    public CreatePostingPage(IPage page) : base(page)
    {
    }

    internal CreatePostingPage(IPage page, UIClient? client) : base(page, client) { }

    public async Task<Result<VoidValue, SystemError>> FillTitle(string title)
    {
        var titleField = _page.GetByLabel("Titre", new() { Exact = true });
        var alert = _page.GetByRole(AriaRole.Alert);
        var errorBanner = _page.GetByRole(AriaRole.Alert).Filter(new() { HasText = "An unhandled error has occurred." });
        await titleField.Or(alert).Or(errorBanner).First.WaitForAsync();

        if (await alert.IsVisibleAsync())
        {
            return Result.Failure<SystemError>(
                SystemError.Of(await alert.InnerTextAsync()));
        }
        if (await errorBanner.IsVisibleAsync())
        {
            return Result.Failure<SystemError>(
                SystemError.Of(await errorBanner.InnerTextAsync()));
        }

        await titleField.FillAsync(title);
        return Result.Success<SystemError>();
    }

    public Task FillDescription(string description) =>
        _page.GetByLabel("Description", new() { Exact = true }).FillAsync(description);

    public Task FillRequiredEducation(string requiredEducation) =>
        _page.GetByLabel("Formation requise", new() { Exact = true }).FillAsync(requiredEducation);

    public async Task<Result<VoidValue, SystemError>> FillLanguageRequirements(LanguageRequirements requirements)
    {
        var editor = _page.GetByRole(AriaRole.Region, new() { Name = "Exigences linguistiques", Exact = true });
        var entries = new List<LanguageRequirementInput>();
        foreach (var (language, skill, level) in new[]
        {
            ("French", "Spoken", requirements.FrenchSpeaking),
            ("French", "Written", requirements.FrenchWriting),
            ("English", "Spoken", requirements.EnglishSpeaking),
            ("English", "Written", requirements.EnglishWriting)
        })
        {
            if (level is not null)
                entries.Add(new(language, skill, level));
        }
        entries.AddRange(requirements.AdditionalRequirements ?? []);
        var added = new HashSet<(string Language, string Skill)>();
        foreach (var entry in entries)
        {
            var language = entry.Language switch
            {
                "French" => "Français",
                "English" => "Anglais",
                _ => throw new InvalidOperationException($"Unsupported language: {entry.Language}.")
            };
            var skill = entry.Skill switch
            {
                "Spoken" => "Parlé",
                "Written" => "Écrit",
                _ => throw new InvalidOperationException($"Unsupported language skill: {entry.Skill}.")
            };
            await editor.GetByLabel("Langue", new() { Exact = true }).ClickAsync();
            await _page.GetByRole(AriaRole.Option, new() { Name = language, Exact = true }).ClickAsync();
            await editor.GetByLabel("Compétence", new() { Exact = true }).ClickAsync();
            await _page.GetByRole(AriaRole.Option, new() { Name = skill, Exact = true }).ClickAsync();
            await editor.GetByLabel("Niveau de compétence", new() { Exact = true }).ClickAsync();
            await _page.GetByRole(AriaRole.Option, new() { Name = entry.Proficiency switch
            {
                "Beginner" => "Débutant",
                "Intermediate" => "Intermédiaire",
                "Advanced" => "Avancé",
                _ => throw new ArgumentOutOfRangeException(nameof(requirements), entry.Proficiency, "Unknown language level.")
            }, Exact = true }).ClickAsync();
            await _page.GetByRole(AriaRole.Button, new() { Name = "Ajouter une exigence", Exact = true }).ClickAsync();
            if (!added.Add((entry.Language, entry.Skill)))
            {
                var alert = editor.GetByRole(AriaRole.Alert);
                await alert.WaitForAsync();
                return Result.Failure<SystemError>(SystemError.Of(await alert.InnerTextAsync()));
            }
        }
        foreach (var removed in requirements.RemovedRequirements ?? [])
        {
            var language = removed.Language == "French" ? "Français" : "Anglais";
            var skill = removed.Skill == "Spoken" ? "Parlé" : "Écrit";
            await editor.GetByRole(AriaRole.Button, new()
                { Name = $"Retirer l'exigence {language} {skill}", Exact = true }).ClickAsync();
        }
        return Result.Success<SystemError>();
    }

    public async Task<Result<CreatePostingResponse, SystemError>> ClickCreatePosting()
    {
        var response = await _page.RunAndWaitForResponseAsync(
            () => _page.GetByRole(AriaRole.Button, new() { Name = "Créer l'offre", Exact = true }).ClickAsync(),
            response => response.Request.Method == "POST" && new Uri(response.Url).AbsolutePath == "/postings");

        var alert = _page.GetByRole(AriaRole.Alert);
        var errorBanner = _page.GetByRole(AriaRole.Alert).Filter(new() { HasText = "An unhandled error has occurred." });
        var postings = _page.GetByRole(AriaRole.List, new() { Name = "Offres", Exact = true });
        await postings.Or(alert).Or(errorBanner).First.WaitForAsync();

        if (await alert.IsVisibleAsync())
        {
            return Result<CreatePostingResponse, SystemError>.Failure(
                SystemError.Of(await alert.InnerTextAsync()));
        }
        if (await errorBanner.IsVisibleAsync())
        {
            return Result<CreatePostingResponse, SystemError>.Failure(
                SystemError.Of(await errorBanner.InnerTextAsync()));
        }

        var createdPosting = await response.JsonAsync()
            ?? throw new InvalidOperationException("The API returned no created posting.");
        var createdId = createdPosting.GetProperty("id").GetInt32();
        var status = createdPosting.GetProperty("status").GetString()
            ?? throw new InvalidOperationException("The API returned no posting status.");
        var createdStatus = Enum.Parse<DialDen.RLS.Abstractions.Postings.PostingStatus>(
            status,
            ignoreCase: false);
        var postingLink = await new PostingsPage(_page, _client).FindPostingLink(createdId);
        var createdTitle = await postingLink.GetByRole(AriaRole.Heading, new() { Level = 3 }).InnerTextAsync();
        return Result<CreatePostingResponse, SystemError>.Success(
            new CreatePostingResponse(createdId, createdTitle, createdStatus)
            {
                Description = createdPosting.GetProperty("description").GetString()
                    ?? throw new InvalidOperationException("The API returned no posting description."),
                LanguageRequirements = createdPosting.GetProperty("languageRequirements")
                    .Deserialize<LanguageRequirements>()
            });
    }
}
