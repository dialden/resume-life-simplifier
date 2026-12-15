using System.Globalization;
using System.Text.Json;
using DialDen.RLS.Tests.Core.Clients;
using DialDen.RLS.Tests.Core.Drivers.RLS.Dtos;
using WireMock.Admin.Mappings;

namespace DialDen.RLS.Tests.Core.Drivers.ResumeAnalysis;

public sealed class WireMockResumeAnalysisDriver(
    string callbackHost, WireMockMappings mappings) : IResumeAnalysisDriver, IAsyncDisposable
{
    private PendingResumeAnalysisResponse? _pendingResponse;
    private PendingResumeAnalysisResponse? _pendingComparison;
    private int _educationCount;

    public async Task FailsAnalysis()
    {
        await mappings.ResetAsync();
        await ConfigureIdentityMetadata();
        await mappings.PostAsync(new MappingModel
        {
            Request = new RequestModel { Path = mappings.PathFor("/api/chat"), Methods = ["POST"] },
            Response = new ResponseModel { StatusCode = 503 }
        });
        await CompletePendingResponse(503, "");
    }

    public async Task ResetAndReturnNoContactsByDefault()
    {
        await FindsContactInformation(new(null, null, null, null, null), holdResponse: false);
    }

    public async ValueTask DisposeAsync()
    {
        if (_pendingResponse is not null)
            await ResetAndReturnNoContactsByDefault();
        if (_pendingComparison is not null)
        {
            _pendingComparison.Complete(503, "");
            await _pendingComparison.DisposeAsync();
            _pendingComparison = null;
        }
    }

    public Task FindsContactInformation(ExtractedContactInformation contacts, bool holdResponse) =>
        ConfigureAnalysis(contacts, Array.Empty<ExtractedEducation>(), holdResponse);

    public Task FindsEducation(
        ExtractedContactInformation contacts, IReadOnlyList<ExtractedEducation> education, bool holdResponse) =>
        ConfigureAnalysis(contacts, education, holdResponse);

    public Task FindsLanguages(
        ExtractedContactInformation contacts, IReadOnlyList<ExtractedEducation> education,
        IReadOnlyList<ExtractedLanguage> languages, bool holdResponse) =>
        ConfigureAnalysis(contacts, education, holdResponse, languages);

    public Task ReturnsInvalidEducation(ExtractedContactInformation contacts) =>
        ConfigureAnalysis(contacts, "invalid", holdResponse: false);

    public Task AssessesCriteria((bool? Met, double Confidence, string? Evidence, int? EvidenceEntry)? education,
        IReadOnlyList<(string Language, string Skill, bool? Met, double Confidence, int? EvidenceEntry)> languages)
    {
        Dictionary<string, object?>? educationResult = null;
        if (education is { } item)
        {
            educationResult = new();
            if (_educationCount > 1)
                educationResult["entryReviews"] = Enumerable.Range(0, _educationCount)
                    .ToDictionary(index => index.ToString(CultureInfo.InvariantCulture), _ => new
                    {
                        discipline = "Assessed discipline",
                        credential = "Assessed credential",
                        comparison = "Education assessment",
                        meetsRequirement = (bool?)null
                    });
            educationResult["candidateEducation"] = new { discipline = (string?)null, level = (string?)null };
            educationResult["requiredEducation"] = new { discipline = (string?)null, level = (string?)null };
            educationResult["basis"] = "Assessment of the candidate's discipline and academic level against the required minimum.";
            educationResult["met"] = item.Met;
            educationResult["confidence"] = item.Confidence;
            educationResult["evidence"] = item.Met is false ? null : item.Evidence;
            educationResult["evidenceEntry"] = item.Met is false ? null : item.EvidenceEntry;
        }
        var content = JsonSerializer.Serialize(new
        {
            education = educationResult,
            languages = languages.ToDictionary(item => $"{item.Language}{item.Skill}", item => new
            {
                met = item.Met, confidence = item.Confidence,
                evidenceEntry = item.EvidenceEntry
            })
        });
        var body = JsonSerializer.Serialize(new { model = "qwen2.5vl:7b", message = new { role = "assistant", content }, done = true, done_reason = "stop" });
        return mappings.PostAsync(new MappingModel
        {
            Priority = 1,
            Request = new RequestModel
            {
                Path = mappings.PathFor("/api/chat"),
                Methods = ["POST"],
                Body = new BodyModel { Matcher = new MatcherModel
                    { Name = "WildcardMatcher", Pattern = "*Assess every requested criterion*" } }
            },
            Response = new ResponseModel
            {
                StatusCode = 200,
                Headers = new Dictionary<string, object> { ["Content-Type"] = "application/json" },
                Body = body
            }
        });
    }

    public Task FailsEducationComparison() =>
        mappings.PostAsync(new MappingModel
        {
            Priority = 1,
            Request = new RequestModel
            {
                Path = mappings.PathFor("/api/chat"),
                Methods = ["POST"],
                Body = new BodyModel { Matcher = new MatcherModel
                    { Name = "WildcardMatcher", Pattern = "*Assess every requested criterion*" } }
            },
            Response = new ResponseModel { StatusCode = 503 }
        });

    public async Task HoldEducationComparison()
    {
        var chatPath = mappings.PathFor("/api/chat");
        _pendingComparison = new PendingResumeAnalysisResponse(chatPath);
        var proxyUrl = await _pendingComparison.Start(callbackHost);
        await mappings.PostAsync(new MappingModel
        {
            Priority = 1,
            Request = new RequestModel
            {
                Path = chatPath,
                Methods = ["POST"],
                Body = new BodyModel { Matcher = new MatcherModel
                    { Name = "WildcardMatcher", Pattern = "*Assess every requested criterion*" } }
            },
            Response = new ResponseModel { ProxyUrl = proxyUrl }
        });
    }

    private async Task ConfigureAnalysis(
        ExtractedContactInformation contacts, object education, bool holdResponse,
        IReadOnlyList<ExtractedLanguage>? languages = null)
    {
        _educationCount = education is IReadOnlyList<ExtractedEducation> entries ? entries.Count : 0;
        await mappings.ResetAsync();
        await ConfigureIdentityMetadata();
        var fields = new Dictionary<string, object?>
        {
            ["name"] = contacts.Name, ["email"] = contacts.Email, ["phoneNumber"] = contacts.PhoneNumber,
            ["postalAddress"] = contacts.PostalAddress, ["linkedInUrl"] = contacts.LinkedInUrl,
            ["education"] = education is IReadOnlyList<ExtractedEducation> extractedEducation
                ? extractedEducation.Select(entry => new
                {
                    entry.Institution,
                    entry.Qualification,
                    dates = new[] { entry.StartDate, entry.EndDate }.Where(date => date is not null).ToArray()
                }).ToArray()
                : education,
            ["languages"] = (languages ?? Array.Empty<ExtractedLanguage>())
                .Select(language => new { language.Language, language.Proficiency, language.Skill }).ToArray()
        };
        var content = JsonSerializer.Serialize(fields, JsonSerializerOptions.Web);
        var body = JsonSerializer.Serialize(new
        {
            model = "qwen2.5vl:7b",
            created_at = "2026-01-01T00:00:00Z",
            message = new
            {
                role = "assistant",
                content
            },
            done = true,
            done_reason = "stop"
        });
        await CompletePendingResponse(200, body);
        var chatPath = mappings.PathFor("/api/chat");
        if (holdResponse)
        {
            _pendingResponse = new PendingResumeAnalysisResponse(chatPath);
            var proxyUrl = await _pendingResponse.Start(callbackHost);
            await mappings.PostAsync(new MappingModel
            {
                Request = new RequestModel { Path = chatPath, Methods = ["POST"] },
                Response = new ResponseModel { ProxyUrl = proxyUrl }
            });
            return;
        }
        await mappings.PostAsync(new MappingModel
        {
            Priority = 10,
            Request = new RequestModel
            {
                Path = chatPath,
                Methods = ["POST"]
            },
            Response = new ResponseModel
            {
                StatusCode = 200,
                Headers = new Dictionary<string, object> { ["Content-Type"] = "application/json" },
                Body = body
            }
        });
    }

    private async Task CompletePendingResponse(int statusCode, string body)
    {
        if (_pendingResponse is null)
            return;
        _pendingResponse.Complete(statusCode, body);
        await _pendingResponse.DisposeAsync();
        _pendingResponse = null;
    }

    private Task ConfigureIdentityMetadata() =>
        mappings.PostAsync(new MappingModel
        {
            Request = new RequestModel
            {
                Path = mappings.PathFor("/computeMetadata/v1/instance/service-accounts/default/identity"),
                Methods = ["GET"],
                Params =
                [
                    new ParamModel
                    {
                        Name = "audience",
                        Matchers = [new MatcherModel { Name = "ExactMatcher", Pattern = "https://test-resume-analysis.run.app" }]
                    }
                ],
                Headers =
                [
                    new HeaderModel
                    {
                        Name = "Metadata-Flavor",
                        Matchers = [new MatcherModel { Name = "ExactMatcher", Pattern = "Google" }]
                    }
                ]
            },
            Response = new ResponseModel
            {
                StatusCode = 200,
                Headers = new Dictionary<string, object> { ["Metadata-Flavor"] = "Google" },
                Body = "test-identity-token"
            }
        });
}
