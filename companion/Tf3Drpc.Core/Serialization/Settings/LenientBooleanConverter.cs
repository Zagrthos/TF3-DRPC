using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tf3Drpc.Core.Serialization.Settings;

/// <summary>
/// Reads a flag of the settings so that a value of the wrong type costs only that flag, never the other settings.
/// </summary>
internal sealed class LenientBooleanConverter : JsonConverter<bool>
{
    public override bool Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        // Everything else, such as a text or a number, counts as false.
        bool value = reader.TokenType is JsonTokenType.True;

        reader.Skip();

        return value;
    }

    public override void Write(Utf8JsonWriter writer, bool value, JsonSerializerOptions options)
        => writer.WriteBooleanValue(value);
}
