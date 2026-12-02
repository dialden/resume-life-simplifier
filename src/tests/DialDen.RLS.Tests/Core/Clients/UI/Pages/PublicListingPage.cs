using System.Globalization;
using DialDen.RLS.Tests.Core.Drivers.RLS.Dtos;
using Microsoft.Playwright;

namespace DialDen.RLS.Tests.Core.Clients.UI.Pages;

public sealed class PublicListingPage(IPage page)
{
    public async Task<Result<VoidValue, SystemError>> Apply(string name, string email, byte[] resume)
    {
        var listing = await ReadListing();
        if (listing.IsFailure)
        {
            return Result.Failure<SystemError>(listing.Error);
        }

        var apply = page.GetByTestId("apply-to-posting");
        if (!await apply.IsVisibleAsync())
        {
            return Result.Failure<SystemError>(SystemError.Of("The public listing has no application action."));
        }

        await apply.ClickAsync();
        return await new ApplicationPage(page).Submit(name, email, resume);
    }

    public async Task<Result<PublicListingResponse, SystemError>> ReadListing()
    {
        var listing = page.Locator("section[data-posting-id]");
        var notFound = page.GetByTestId("public-listing-not-found");
        var alert = page.GetByRole(AriaRole.Alert).Filter(new() { Visible = true });
        await listing.Or(notFound).Or(alert).First.WaitForAsync();
        if (await notFound.IsVisibleAsync())
        {
            return Result<PublicListingResponse, SystemError>.Failure(SystemError.Of("Public listing not found."));
        }
        if (await alert.IsVisibleAsync())
        {
            return Result<PublicListingResponse, SystemError>.Failure(SystemError.Of(await alert.InnerTextAsync()));
        }

        var id = int.Parse(await listing.GetAttributeAsync("data-posting-id")
            ?? throw new InvalidOperationException("The public listing has no posting identifier."),
            CultureInfo.InvariantCulture);
        var title = await listing.GetByRole(AriaRole.Heading, new() { Level = 1 }).InnerTextAsync();
        var description = await listing.GetByTestId("public-listing-description").InnerTextAsync();
        var canonicalLink = page.Locator("head link[rel='canonical']");
        var address = await canonicalLink.GetAttributeAsync("href")
            ?? throw new InvalidOperationException("The public listing has no canonical address.");
        return Result<PublicListingResponse, SystemError>.Success(
            new PublicListingResponse(id, title, description,
                await listing.GetByTestId("public-listing-required-education").CountAsync() == 0
                    ? null
                    : await listing.GetByTestId("public-listing-required-education").InnerTextAsync())
            {
                PublicListingUrl = new Uri(address, UriKind.Absolute),
                LanguageRequirements = await ReadLanguageRequirements(listing)
            });
    }

    private static async Task<LanguageRequirements?> ReadLanguageRequirements(ILocator listing)
    {
        var requirements = listing.GetByTestId("public-listing-language-requirements");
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
