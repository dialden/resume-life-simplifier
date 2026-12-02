using System.Text.Json.Serialization;

namespace DialDen.RLS.Tests.Core.Drivers.RLS.Dtos;

[JsonConverter(typeof(LanguageRequirementsJsonConverter))]
public sealed record LanguageRequirements(
    string? FrenchSpeaking = null, string? FrenchWriting = null,
    string? EnglishSpeaking = null, string? EnglishWriting = null)
{
    [JsonIgnore]
    public IReadOnlyList<LanguageRequirementInput>? AdditionalRequirements { get; init; }

    [JsonIgnore]
    public IReadOnlyList<LanguageRequirementInput>? RemovedRequirements { get; init; }

    public LanguageRequirements With(string language, string skill, string proficiency) => (language, skill) switch
    {
        ("French", "Spoken") when FrenchSpeaking is null => this with { FrenchSpeaking = proficiency },
        ("French", "Written") when FrenchWriting is null => this with { FrenchWriting = proficiency },
        ("English", "Spoken") when EnglishSpeaking is null => this with { EnglishSpeaking = proficiency },
        ("English", "Written") when EnglishWriting is null => this with { EnglishWriting = proficiency },
        _ => this with
        {
            AdditionalRequirements = [.. AdditionalRequirements ?? [], new(language, skill, proficiency)]
        }
    };

    public LanguageRequirements Without(string language, string skill) => this with
    {
        RemovedRequirements = [.. RemovedRequirements ?? [], new(language, skill, "")]
    };
}
