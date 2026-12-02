using System.Text.Json;
using System.Text.Json.Serialization;

namespace DialDen.RLS.Tests.Core.Drivers.RLS.Dtos;

public sealed class LanguageRequirementsJsonConverter : JsonConverter<LanguageRequirements>
{
    public override LanguageRequirements Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        var result = new LanguageRequirements();
        var seen = new HashSet<(string Language, string Skill)>();
        foreach (var item in document.RootElement.EnumerateArray())
        {
            var language = item.GetProperty("language").GetString()
                ?? throw new JsonException("Missing language.");
            var skill = item.GetProperty("skill").GetString()
                ?? throw new JsonException("Missing skill.");
            var proficiency = item.GetProperty("proficiency").GetString()
                ?? throw new JsonException("Missing proficiency.");
            if (!seen.Add((language, skill)))
                throw new JsonException("Duplicate language requirement.");
            result = result.With(language, skill, proficiency);
        }
        return result;
    }

    public override void Write(Utf8JsonWriter writer, LanguageRequirements value, JsonSerializerOptions options)
    {
        writer.WriteStartArray();
        WriteUnlessRemoved("French", "Spoken", value.FrenchSpeaking);
        WriteUnlessRemoved("French", "Written", value.FrenchWriting);
        WriteUnlessRemoved("English", "Spoken", value.EnglishSpeaking);
        WriteUnlessRemoved("English", "Written", value.EnglishWriting);
        foreach (var requirement in value.AdditionalRequirements ?? [])
            WriteUnlessRemoved(requirement.Language, requirement.Skill, requirement.Proficiency);
        writer.WriteEndArray();

        void WriteUnlessRemoved(string language, string skill, string? proficiency)
        {
            if (value.RemovedRequirements?.Any(item => item.Language == language && item.Skill == skill) != true)
                WriteRequirement(writer, language, skill, proficiency);
        }
    }

    private static void WriteRequirement(Utf8JsonWriter writer, string language, string skill, string? proficiency)
    {
        if (proficiency is null)
            return;
        writer.WriteStartObject();
        writer.WriteString("language", language);
        writer.WriteString("skill", skill);
        writer.WriteString("proficiency", proficiency);
        writer.WriteEndObject();
    }
}
