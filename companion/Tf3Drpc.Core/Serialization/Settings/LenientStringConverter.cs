using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tf3Drpc.Core.Serialization.Settings;

/// <summary>
/// Reads a text of the settings so that a value of the wrong type costs only that text, never the other settings.
/// </summary>
internal sealed class LenientStringConverter : JsonConverter<string>
{
    public override bool HandleNull
        => true;

    public override string Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        // An empty text becomes the default when the settings are normalised.
        string value = (reader.TokenType is JsonTokenType.String) ? (reader.GetString() ?? string.Empty) : string.Empty;

        reader.Skip();

        return value;
    }

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
        => writer.WriteStringValue(value);
}
