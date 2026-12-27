using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tf3Drpc.Core.Serialization.GameLog;

/// <summary>
/// Reads an integer that the mod may have written as a fraction or with an exponent (<c language="text">1.5</c>, <c language="text">1.44228e+07</c>).
/// </summary>
internal sealed class LenientInt64Converter : JsonConverter<long?>
{
    /// <summary>
    /// 2^63 is exactly representable as a double, and long.MaxValue is not.
    /// </summary>
    private const double LongRangeLimit = 9223372036854775808.0;

    public override long? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType is not JsonTokenType.Number)
            throw new JsonException();

        if (reader.TryGetInt64(out long integer))
            return integer;

        if (!reader.TryGetDouble(out double number) || double.IsNaN(number))
            return null;

        // The conversion rounds towards zero, and a number outside the range of a long is no value.
        return (number is >= -LongRangeLimit and < LongRangeLimit) ? long.CreateChecked(number) : null;
    }

    public override void Write(Utf8JsonWriter writer, long? value, JsonSerializerOptions options)
    {
        if (value is long number)
        {
            writer.WriteNumberValue(number);
        }
        else
        {
            writer.WriteNullValue();
        }
    }
}
