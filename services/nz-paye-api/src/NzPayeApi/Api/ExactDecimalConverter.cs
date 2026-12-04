using System.Text.Json;
using System.Text.Json.Serialization;

namespace NzPayeApi.Api;

/// <summary>
/// Reads a JSON number into a decimal without letting a negative number turn
/// into zero. decimal keeps at most 28 decimal places, so a tiny negative such
/// as -1.4e-45 would otherwise round to 0 while being read, and pass a
/// "must not be negative" check. Found by the contract tests (Schemathesis).
/// </summary>
public sealed class ExactDecimalConverter : JsonConverter<decimal>
{
    public override decimal Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.Number)
        {
            throw new JsonException("Expected a number.");
        }

        var value = reader.GetDecimal();

        // The raw number was negative, but decimal rounded it to zero.
        if (value == 0 && reader.TryGetDouble(out var raw) && raw < 0)
        {
            throw new JsonException("Negative numbers are not allowed here.");
        }

        return value;
    }

    public override void Write(Utf8JsonWriter writer, decimal value, JsonSerializerOptions options) =>
        writer.WriteNumberValue(value);
}
