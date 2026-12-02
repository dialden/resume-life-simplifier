using System.Globalization;
using System.Text.RegularExpressions;
using DialDen.RLS.Tests.Core.Drivers.RLS.Dtos;
using Microsoft.Playwright;
using PostingStatus = DialDen.RLS.Abstractions.Postings.PostingStatus;

namespace DialDen.RLS.Tests.Core.Clients.UI.Pages;

public class PostingsPage : BasePage
{
    public PostingsPage(IPage page) : base(page)
    {
    }

    internal PostingsPage(IPage page, UIClient? client) : base(page, client) { }

    public async Task<Result<CreatePostingResponse, SystemError>> CreatePosting(
        string title, string description, string? requiredEducation, LanguageRequirements? languageRequirements)
    {
        await _page.GetByRole(AriaRole.Link, new() { Name = "Créer une offre", Exact = true }).ClickAsync();
        await _page.WaitForURLAsync("**/postings/create");
        var createPostingPage = new CreatePostingPage(_page, _client);
        var fillTitleResult = await createPostingPage.FillTitle(title);
        if (fillTitleResult.IsFailure)
        {
            return Result<CreatePostingResponse, SystemError>.Failure(fillTitleResult.Error);
        }

        await createPostingPage.FillDescription(description);
        if (requiredEducation is not null)
        {
            await createPostingPage.FillRequiredEducation(requiredEducation);
        }
        if (languageRequirements is not null)
        {
            var requirements = await createPostingPage.FillLanguageRequirements(languageRequirements);
            if (requirements.IsFailure)
                return Result<CreatePostingResponse, SystemError>.Failure(requirements.Error);
        }

        return await createPostingPage.ClickCreatePosting();
    }

    public async Task<Result<ViewPostingResponse, SystemError>> ViewPosting(int id)
    {
        var postings = _page.Locator("ul.posting-list");
        var empty = _page.GetByRole(AriaRole.Status).Filter(new() { HasText = "Aucune offre pour le moment." });
        var alert = _page.GetByRole(AriaRole.Alert);
        var errorBanner = _page.GetByRole(AriaRole.Alert).Filter(new() { HasText = "An unhandled error has occurred." });
        await postings.Or(empty).Or(alert).Or(errorBanner).First.WaitForAsync();

        if (await alert.IsVisibleAsync())
        {
            return Result<ViewPostingResponse, SystemError>.Failure(SystemError.Of(await alert.InnerTextAsync()));
        }
        if (await errorBanner.IsVisibleAsync())
        {
            return Result<ViewPostingResponse, SystemError>.Failure(SystemError.Of(await errorBanner.InnerTextAsync()));
        }

        var postingLink = await FindPostingLink(id);
        if (!await postingLink.IsVisibleAsync())
        {
            return Result<ViewPostingResponse, SystemError>.Failure(
                SystemError.Of($"Posting {id} is not in the postings list."));
        }

        await postingLink.ClickAsync();
        await _page.WaitForURLAsync($"**/postings/{id}");
        return await new PostingPage(_page, _client).ReadPosting();
    }

    public async Task<Result<PublishPostingResponse, SystemError>> PublishPosting(int id, IReadOnlyList<string> jobSiteIds)
    {
        var postingLink = await FindPostingLink(id);
        if (!await postingLink.IsVisibleAsync())
        {
            return Result<PublishPostingResponse, SystemError>.Failure(
                SystemError.Of($"Posting {id} is not in the postings list."));
        }

        var title = await postingLink.GetByRole(AriaRole.Heading, new() { Level = 3 }).InnerTextAsync();
        await _page.GetByRole(AriaRole.Radio, new() { Name = $"Sélectionner l'offre {title}, identifiant {id}" }).ClickAsync();

        var status = _page.GetByTestId($"posting-status-{id}");
        var alert = _page.GetByRole(AriaRole.Alert);
        var publishButton = _page.GetByRole(AriaRole.Button, new() { Name = "Publier la sélection", Exact = true });
        if (await publishButton.IsDisabledAsync())
        {
            return Result<PublishPostingResponse, SystemError>.Failure(
                SystemError.Of("This posting cannot be published again."));
        }
        await publishButton.ClickAsync();
        var dialog = _page.GetByRole(AriaRole.Dialog);
        await dialog.WaitForAsync(new() { Timeout = 5000 });
        foreach (var jobSiteId in jobSiteIds)
        {
            await dialog.GetByTestId($"job-site-{jobSiteId}").CheckAsync();
        }
        var response = await _page.RunAndWaitForResponseAsync(
            () => dialog.GetByRole(AriaRole.Button, new() { Name = "Confirmer la publication", Exact = true }).ClickAsync(),
            response => response.Request.Method == "PATCH" &&
                        new Uri(response.Url).AbsolutePath == $"/postings/{id}");
        if (!response.Ok)
        {
            await alert.WaitForAsync();
            return Result<PublishPostingResponse, SystemError>.Failure(
                SystemError.Of(await alert.InnerTextAsync()));
        }

        await status.Filter(new() { HasText = "Publiée" }).WaitForAsync();
        if (await alert.IsVisibleAsync())
        {
            return Result<PublishPostingResponse, SystemError>.Failure(
                SystemError.Of(await alert.InnerTextAsync()));
        }

        var publishedPosting = await response.JsonAsync()
            ?? throw new InvalidOperationException("The API returned no published posting.");
        var publishedStatus = Enum.Parse<PostingStatus>(publishedPosting.GetProperty("status").GetString()
            ?? throw new InvalidOperationException("The API returned no posting status."), ignoreCase: false);
        var publications = publishedPosting.GetProperty("jobSitePublications").EnumerateArray()
            .Select(publication => new JobSitePublicationResponse(
                publication.GetProperty("jobSiteId").GetString()
                    ?? throw new InvalidOperationException("The API returned no job-site identifier."),
                publication.GetProperty("status").GetString()
                    ?? throw new InvalidOperationException("The API returned no job-site publication status.")))
            .ToArray();
        return Result<PublishPostingResponse, SystemError>.Success(
            new PublishPostingResponse(publishedPosting.GetProperty("id").GetInt32(), publishedStatus)
            {
                PublicListingUrl = await ReadPublicListingAddress(id),
                JobSitePublications = publications
            });
    }

    private async Task<Uri?> ReadPublicListingAddress(int id)
    {
        var link = _page.GetByTestId($"public-listing-link-{id}");
        if (!await link.IsVisibleAsync())
        {
            return null;
        }
        var address = await link.GetAttributeAsync("href")
            ?? throw new InvalidOperationException("The public listing link has no address.");
        return new Uri(address, UriKind.Absolute);
    }

    public async Task<Result<PostingPageResponse, SystemError>> ReadPage(int pageNumber)
    {
        var pagination = _page.GetByTestId("posting-pagination");
        var alert = _page.GetByRole(AriaRole.Alert);
        await pagination.Or(alert).First.WaitForAsync();
        if (!await alert.IsVisibleAsync())
        {
            var totalCount = ReadTotalCount(await _page.GetByRole(AriaRole.Status)
                .Filter(new() { HasText = "Affichage de" }).InnerTextAsync());
            if (pageNumber < 1 || (long)(pageNumber - 1) * 10 >= totalCount && pageNumber > 1)
            {
                await _page.GotoAsync($"/postings?page={pageNumber.ToString(CultureInfo.InvariantCulture)}");
                await pagination.Or(alert).First.WaitForAsync();
            }
        }
        while (!await alert.IsVisibleAsync())
        {
            var current = int.Parse(await pagination.GetAttributeAsync("data-page-number")
                ?? throw new InvalidOperationException("The page number was not displayed."), CultureInfo.InvariantCulture);
            if (current == pageNumber)
            {
                break;
            }
            await MoveToAdjacentPage(current, pageNumber > current);
        }
        if (await alert.IsVisibleAsync())
        {
            return Result<PostingPageResponse, SystemError>.Failure(SystemError.Of(await alert.InnerTextAsync()));
        }

        var items = new List<ViewPostingResponse>();
        foreach (var row in await _page.Locator("ul.posting-list a.posting-row").AllAsync())
        {
            var href = await row.GetAttributeAsync("href")
                ?? throw new InvalidOperationException("A posting row has no destination.");
            var id = int.Parse(href.Split('/').Last(), CultureInfo.InvariantCulture);
            var title = await row.GetByRole(AriaRole.Heading, new() { Level = 3 }).InnerTextAsync();
            var status = ReadPostingStatus(
                await row.GetByTestId($"posting-status-{id}").InnerTextAsync());
            items.Add(new ViewPostingResponse(id, title, status) { JobSitePublications = await ReadJobSitePublications(row) });
        }

        var total = ReadTotalCount(await _page.GetByRole(AriaRole.Status)
            .Filter(new() { HasText = "Affichage de" }).InnerTextAsync());
        var currentPage = int.Parse(await pagination.GetAttributeAsync("data-page-number")
            ?? throw new InvalidOperationException("The page number was not displayed."), CultureInfo.InvariantCulture);
        var pageSize = int.Parse(await pagination.GetAttributeAsync("data-page-size")
            ?? throw new InvalidOperationException("The page size was not displayed."), CultureInfo.InvariantCulture);
        var previous = _page.GetByRole(AriaRole.Link, new() { Name = "Précédent", Exact = true });
        var next = _page.GetByRole(AriaRole.Link, new() { Name = "Suivant", Exact = true });
        var disabledPrevious = _page.GetByRole(AriaRole.Button, new() { Name = "Précédent", Exact = true });
        var disabledNext = _page.GetByRole(AriaRole.Button, new() { Name = "Suivant", Exact = true });
        var previousIsDisabled = await disabledPrevious.IsVisibleAsync() && await disabledPrevious.IsDisabledAsync();
        var nextIsDisabled = await disabledNext.IsVisibleAsync() && await disabledNext.IsDisabledAsync();
        if (await previous.IsVisibleAsync() != (currentPage > 1) ||
            await next.IsVisibleAsync() != ((long)currentPage * pageSize < total) ||
            previousIsDisabled != (currentPage == 1) ||
            nextIsDisabled != ((long)currentPage * pageSize >= total))
        {
            throw new InvalidOperationException("The paging controls do not match the available pages.");
        }

        return Result<PostingPageResponse, SystemError>.Success(new(items, total, currentPage, pageSize));
    }

    public async Task<Result<ViewPostingResponse, SystemError>> ObservePosting(
        int id, Func<ViewPostingResponse, bool> isExpected, TimeSpan timeout)
    {
        var url = _page.Url;
        var pagination = _page.GetByTestId("posting-pagination");
        var pageNumber = int.Parse(await pagination.GetAttributeAsync("data-page-number")
            ?? throw new InvalidOperationException("The page number was not displayed."), CultureInfo.InvariantCulture);
        var deadline = DateTimeOffset.UtcNow + timeout;
        while (true)
        {
            if (_page.Url != url ||
                await pagination.GetAttributeAsync("data-page-number") != pageNumber.ToString(CultureInfo.InvariantCulture))
            {
                return Result<ViewPostingResponse, SystemError>.Failure(SystemError.Of("The displayed postings page changed."));
            }
            var row = _page.Locator($"ul.posting-list a.posting-row[href='/postings/{id}']");
            var posting = new ViewPostingResponse(
                id,
                await row.GetByRole(AriaRole.Heading, new() { Level = 3 }).InnerTextAsync(),
                ReadPostingStatus(await row.GetByTestId($"posting-status-{id}").InnerTextAsync()))
            {
                JobSitePublications = await ReadJobSitePublications(row)
            };
            if (isExpected(posting) || DateTimeOffset.UtcNow >= deadline)
            {
                return Result<ViewPostingResponse, SystemError>.Success(posting);
            }
            await Task.Delay(250);
        }
    }

    public async Task<ILocator> FindPostingLink(int id)
    {
        var postings = _page.Locator("ul.posting-list");
        var link = postings.Locator($"a.posting-row[href='/postings/{id}']");
        var pagination = _page.GetByTestId("posting-pagination");
        await pagination.WaitForAsync();
        while (!await link.IsVisibleAsync())
        {
            var next = _page.GetByRole(AriaRole.Link, new() { Name = "Suivant", Exact = true });
            if (!await next.IsVisibleAsync())
            {
                break;
            }
            var current = int.Parse(await pagination.GetAttributeAsync("data-page-number")
                ?? throw new InvalidOperationException("The page number was not displayed."), CultureInfo.InvariantCulture);
            await MoveToAdjacentPage(current, true);
            var alert = _page.GetByRole(AriaRole.Alert);
            if (await alert.IsVisibleAsync())
            {
                throw new InvalidOperationException(await alert.InnerTextAsync());
            }
        }
        return link;
    }

    private async Task MoveToAdjacentPage(int current, bool forward)
    {
        var target = forward ? current + 1 : current - 1;
        await _page.GetByRole(AriaRole.Link, new()
        {
            Name = forward ? "Suivant" : "Précédent", Exact = true
        }).ClickAsync();
        await _page.Locator($"[data-testid='posting-pagination'][data-page-number='{target}']")
            .Or(_page.GetByRole(AriaRole.Alert)).First.WaitForAsync();
    }

    private static long ReadTotalCount(string summary)
    {
        var match = Regex.Match(summary, @"\bsur (?<total>\d+) offres?\b", RegexOptions.CultureInvariant);
        if (!match.Success)
        {
            throw new InvalidOperationException($"The postings summary had an unexpected format: {summary}");
        }

        return long.Parse(match.Groups["total"].Value, CultureInfo.InvariantCulture);
    }
}
