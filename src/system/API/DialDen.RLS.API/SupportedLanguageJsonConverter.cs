using System.Text.Json;
using System.Text.Json.Serialization;
using DialDen.RLS.Abstractions.Languages;

namespace DialDen.RLS.API;

public sealed class SupportedLanguageJsonConverter : JsonConverter<SupportedLanguage>
{
    public override SupportedLanguage Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
            throw new JsonException("A language must be text.");
        var value = reader.GetString();
        if (string.Equals(value, "French", StringComparison.OrdinalIgnoreCase))
            return SupportedLanguage.French;
        if (string.Equals(value, "English", StringComparison.OrdinalIgnoreCase))
            return SupportedLanguage.English;

        // An invalid value is validated by the domain and returned as a localized field error.
        return default;
    }

    public override void Write(Utf8JsonWriter writer, SupportedLanguage value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value switch
        {
            SupportedLanguage.French => "French",
            SupportedLanguage.English => "English",
            _ => throw new JsonException("An unsupported language cannot be serialized.")
        });
}
