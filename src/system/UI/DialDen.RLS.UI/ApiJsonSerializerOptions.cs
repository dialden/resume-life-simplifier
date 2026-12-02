using System.Text.Json;
using System.Text.Json.Serialization;
using DialDen.RLS.Abstractions.Applications;
using DialDen.RLS.Abstractions.Languages;
using DialDen.RLS.Abstractions.Postings;

namespace DialDen.RLS.UI;

internal static class ApiJsonSerializerOptions
{
    public static JsonSerializerOptions Default { get; } = new(JsonSerializerDefaults.Web)
    {
        Converters =
        {
            new JsonStringEnumConverter<PostingStatus>(),
            new JsonStringEnumConverter<LanguageProficiency>(allowIntegerValues: false),
            new JsonStringEnumConverter<LanguageSkill>(allowIntegerValues: false),
            new JsonStringEnumConverter<SupportedLanguage>(allowIntegerValues: false),
            new JsonStringEnumConverter<JobSitePublicationStatus>(),
            new JsonStringEnumConverter<ApplicationStatus>(),
            new JsonStringEnumConverter<ApplicationReviewGroup>()
        }
    };
}
