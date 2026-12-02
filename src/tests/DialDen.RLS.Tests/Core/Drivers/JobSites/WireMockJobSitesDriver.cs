using DialDen.RLS.Tests.Core.Clients;
using DialDen.RLS.Tests.Core.Drivers.RLS.Dtos;
using WireMock.Admin.Mappings;
using WireMock.Admin.Requests;
using WireMock.Client;
using System.Globalization;

namespace DialDen.RLS.Tests.Core.Drivers.JobSites;

public sealed class WireMockJobSitesDriver(
    IWireMockAdminApi adminApi, IReadOnlyList<string> jobSiteIds, WireMockMappings mappings) : IJobSitesDriver
{
    public async Task<IReadOnlyList<LanguageRequirements?>> LanguageRequirementsReceivedFor(string jobSiteId, int postingId)
    {
        var requests = await RequestsFor(jobSiteId, postingId);
        return requests.Select(request =>
        {
            string? Read(string key) => request.Query!.TryGetValue(key, out var value) ? value.Single() : null;
            var requirements = new LanguageRequirements(
                Read("frenchSpeaking"), Read("frenchWriting"), Read("englishSpeaking"), Read("englishWriting"));
            return requirements == new LanguageRequirements() ? null : requirements;
        }).ToArray();
    }

    public async Task<IReadOnlyList<string?>> EducationReceivedFor(string jobSiteId, int postingId)
    {
        var values = new List<string?>();
        foreach (var request in await RequestsFor(jobSiteId, postingId))
        {
            if (request.Query!.TryGetValue("requiredEducation", out var education))
                values.AddRange(education);
            else
                values.Add(null);
        }
        return values;
    }

    public async Task<IReadOnlyList<Uri?>> PublicListingAddressesReceivedFor(string jobSiteId, int postingId)
    {
        var addresses = new List<Uri?>();
        foreach (var request in await RequestsFor(jobSiteId, postingId))
        {
            if (!request.Query!.TryGetValue("publicListingUrl", out var urls))
            {
                addresses.Add(null);
            }
            else
            {
                addresses.AddRange(urls.Select(address => new Uri(address, UriKind.Absolute)));
            }
        }
        return addresses;
    }

    private async Task<IReadOnlyList<LogRequestModel>> RequestsFor(string jobSiteId, int postingId)
    {
        var requests = new List<LogRequestModel>();
        foreach (var entry in await adminApi.GetRequestsAsync())
        {
            var request = entry.Request
                ?? throw new InvalidOperationException("The job-site request log contains no request.");
            if (request.Path == mappings.PathFor($"/publish/{Uri.EscapeDataString(jobSiteId)}")
                && request.Query is not null
                && request.Query.TryGetValue("postingId", out var ids)
                && ids.Contains(postingId.ToString(CultureInfo.InvariantCulture)))
                requests.Add(request);
        }
        return requests;
    }

    public async Task ResetAndAcceptByDefault()
    {
        await mappings.ResetAsync();
        foreach (var jobSiteId in jobSiteIds)
        {
            await PostMapping(jobSiteId, postingId: ".*", accepts: true, matcher: "RegexMatcher");
        }
    }

    public Task SetResponse(string jobSiteId, int postingId, bool accepts, TimeSpan delay) =>
        PostMapping(jobSiteId, postingId.ToString(CultureInfo.InvariantCulture), accepts, delay: delay);

    private Task PostMapping(
        string jobSiteId, string postingId, bool accepts, string matcher = "ExactMatcher", TimeSpan delay = default) =>
        mappings.PostAsync(new MappingModel
        {
            Request = new RequestModel
            {
                Path = mappings.PathFor($"/publish/{Uri.EscapeDataString(jobSiteId)}"),
                Methods = ["POST"],
                Params =
                [
                    new ParamModel
                    {
                        Name = "postingId",
                        Matchers = [new MatcherModel { Name = matcher, Pattern = postingId }]
                    }
                ]
            },
            Response = new ResponseModel
            {
                StatusCode = accepts ? 204 : 422,
                Delay = delay > TimeSpan.Zero ? (int)delay.TotalMilliseconds : null
            }
        });
}
