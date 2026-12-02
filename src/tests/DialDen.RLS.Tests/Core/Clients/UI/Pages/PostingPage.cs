using System.Globalization;
using DialDen.RLS.Tests.Core.Drivers.RLS.Dtos;
using Microsoft.Playwright;

namespace DialDen.RLS.Tests.Core.Clients.UI.Pages;

public class PostingPage : BasePage
{
    public PostingPage(IPage page) : base(page)
    {
    }

    internal PostingPage(IPage page, UIClient? client) : base(page, client) { }

    public async Task<Result<IReadOnlyList<ApplicationResponse>, SystemError>> ReadApplications()
    {
        var posting = await ReadPosting();
        if (posting.IsFailure)
        {
            return Result<IReadOnlyList<ApplicationResponse>, SystemError>.Failure(posting.Error);
        }

        await _page.GetByTestId("view-applicants").ClickAsync();
        return await new ApplicantsPage(_page).ReadApplications();
    }

    public async Task<Result<byte[], SystemError>> DownloadResume(int applicationId)
    {
        var applications = await ReadApplications();
        if (applications.IsFailure)
        {
            return Result<byte[], SystemError>.Failure(applications.Error);
        }

        return await new ApplicantsPage(_page).DownloadResume(applicationId);
    }

    /// <summary>Reads the displayed posting repeatedly, without reloading or navigating.</summary>
    public async Task<Result<ViewPostingResponse, SystemError>> ObservePosting(
        Func<ViewPostingResponse, bool> isExpected, TimeSpan timeout)
    {
        var url = _page.Url;
        var deadline = DateTimeOffset.UtcNow + timeout;
        while (true)
        {
            var posting = await ReadPosting();
            if (_page.Url != url)
            {
                return Result<ViewPostingResponse, SystemError>.Failure(
                    SystemError.Of($"The page navigated from {url} to {_page.Url} while being observed."));
            }
            if (posting.IsFailure || isExpected(posting.Value) || DateTimeOffset.UtcNow >= deadline)
            {
                return posting;
            }
            await _page.WaitForTimeoutAsync(250);
        }
    }

    public async Task<Result<ViewPostingResponse, SystemError>> ReadPosting()
    {
        var details = _page.GetByRole(AriaRole.Region, new() { Name = "Détails de l'offre | Resume Life Simplifier", Exact = true });
        var alert = _page.GetByRole(AriaRole.Alert);
        var errorBanner = _page.GetByRole(AriaRole.Alert).Filter(new() { HasText = "An unhandled error has occurred." });
        await WaitForAsync(details.Or(alert).Or(errorBanner), "posting",
            ("details", details), ("alert", alert), ("errorBanner", errorBanner),
            ("alertIncludingHidden", _page.GetByRole(AriaRole.Alert, new() { IncludeHidden = true })));

        if (await alert.IsVisibleAsync())
        {
            return Result<ViewPostingResponse, SystemError>.Failure(SystemError.Of(await alert.InnerTextAsync()));
        }
        if (await errorBanner.IsVisibleAsync())
        {
            return Result<ViewPostingResponse, SystemError>.Failure(SystemError.Of(await errorBanner.InnerTextAsync()));
        }

        var definitions = details.GetByRole(AriaRole.Definition);
        var id = int.Parse(await definitions.Nth(0).InnerTextAsync(), CultureInfo.InvariantCulture);
        var title = await details.GetByRole(AriaRole.Heading, new() { Level = 2 }).InnerTextAsync();
        var status = ReadPostingStatus(
            await details.GetByRole(AriaRole.Definition).Nth(2).InnerTextAsync());
        return Result<ViewPostingResponse, SystemError>.Success(
            new ViewPostingResponse(id, title, status)
            {
                Description = await details.GetByTestId("posting-description").InnerTextAsync(),
                RequiredEducation = await details.GetByTestId("posting-required-education").CountAsync() == 0
                    ? null
                    : await details.GetByTestId("posting-required-education").InnerTextAsync(),
                LanguageRequirements = await ReadLanguageRequirements(details),
                JobSitePublications = await ReadJobSitePublications(details)
            });
    }

    private static async Task<LanguageRequirements?> ReadLanguageRequirements(ILocator details)
    {
        var requirements = details.GetByTestId("posting-language-requirements");
        if (await requirements.CountAsync() == 0)
            return null;
        async Task<string?> Read(string id)
        {
            var value = requirements.GetByTestId(id);
            if (await value.CountAsync() == 0) return null;
            return (await value.InnerTextAsync()).Trim() switch
            {
                "Débutant" => "Beginner",
                "Intermédiaire" => "Intermediate",
                "Avancé" => "Advanced",
                var displayed => throw new InvalidOperationException($"Unknown language level: {displayed}.")
            };
        }
        return new(await Read("french-speaking"), await Read("french-writing"),
            await Read("english-speaking"), await Read("english-writing"));
    }
}
