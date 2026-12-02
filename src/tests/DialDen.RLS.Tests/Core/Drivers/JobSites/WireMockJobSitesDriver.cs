using DialDen.RLS.Tests.Core.Clients;
using DialDen.RLS.Tests.Core.Drivers.RLS.Dtos;
using WireMock.Admin.Mappings;
using WireMock.Admin.Requests;
using WireMock.Client;
using System.Globalization;
using System.Xml.Linq;

namespace DialDen.RLS.Tests.Core.Drivers.JobSites;

public sealed class WireMockJobSitesDriver(
    IWireMockAdminApi adminApi, IReadOnlyList<string> jobSiteIds, WireMockMappings mappings,
    bool jobillicoAdapter = false) : IJobSitesDriver
{
    public async Task<IReadOnlyList<LanguageRequirements?>> LanguageRequirementsReceivedFor(string jobSiteId, int postingId)
    {
        var requests = await RequestsFor(jobSiteId, postingId);
        if (jobillicoAdapter)
        {
            return requests.Select(request =>
            {
                var job = ParseJob(request);
                var requirements = new LanguageRequirements(
                    ReadProficiency(job, "efrenchspeaking"),
                    ReadProficiency(job, "efrenchwriting"),
                    ReadProficiency(job, "eenglishspeaking"),
                    ReadProficiency(job, "eenglishwriting"));
                return requirements == new LanguageRequirements() ? null : requirements;
            }).ToArray();
        }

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
            if (jobillicoAdapter)
            {
                if (request.Path == mappings.PathFor("/api/push")
                    && request.Method == "POST"
                    && int.TryParse(ParseJob(request).Element("srefnumber")?.Value,
                        NumberStyles.None, CultureInfo.InvariantCulture, out var referenceNumber)
                    && referenceNumber == postingId)
                    requests.Add(request);
                continue;
            }
            if (request.Path == mappings.PathFor($"/publish/{Uri.EscapeDataString(jobSiteId)}")
                && request.Query is not null
                && request.Query.TryGetValue("postingId", out var ids)
                && ids.Contains(postingId.ToString(CultureInfo.InvariantCulture)))
                requests.Add(request);
        }
        return requests;
    }

    private static XElement ParseJob(LogRequestModel request)
    {
        var body = request.Body
            ?? throw new InvalidOperationException("The Jobillico request log contains no body.");
        return XDocument.Parse(body).Root?.Element("job")
            ?? throw new InvalidOperationException("The Jobillico request contains no job.");
    }

    private static string? ReadProficiency(XElement job, string field) =>
        job.Element(field)?.Value switch
        {
            null => null,
            "BEG" => "Beginner",
            "INT" => "Intermediate",
            "ADV" => "Advanced",
            var code => throw new InvalidOperationException($"Unknown Jobillico proficiency code: {code}.")
        };

    public async Task ResetAndAcceptByDefault()
    {
        await mappings.ResetAsync();
        if (jobillicoAdapter)
        {
            await PostJobillicoMapping(accepts: true);
            return;
        }
        foreach (var jobSiteId in jobSiteIds)
        {
            await PostMapping(jobSiteId, postingId: ".*", accepts: true, matcher: "RegexMatcher");
        }
    }

    public Task SetResponse(string jobSiteId, int postingId, bool accepts, TimeSpan delay) =>
        jobillicoAdapter
            ? PostJobillicoMapping(accepts, delay)
            : PostMapping(jobSiteId, postingId.ToString(CultureInfo.InvariantCulture), accepts, delay: delay);

    private async Task PostJobillicoMapping(bool accepts, TimeSpan delay = default) =>
        await mappings.PostAsync(new MappingModel
        {
            Request = new RequestModel
            {
                Path = mappings.PathFor("/api/push"),
                Methods = ["POST"]
            },
            Response = new ResponseModel
            {
                StatusCode = 200,
                Delay = delay > TimeSpan.Zero ? (int)delay.TotalMilliseconds : null,
                Headers = new Dictionary<string, object> { ["Content-Type"] = "application/xml" },
                Body = accepts
                    ? "<results><job><ijob>123</ijob></job></results>"
                    : "<results><error>Rejected</error></results>"
            }
        });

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
