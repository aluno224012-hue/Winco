using System.Text.Json;
using System.Text.Json.Serialization;
using Winco.Core.Rules;

namespace Winco.Core.Config;

public static class WincoJson
{
    public static JsonSerializerOptions Options { get; } = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters =
        {
            new JsonStringEnumConverter(JsonNamingPolicy.CamelCase),
            new RgbColorConverter()
        }
    };

    private sealed class RgbColorConverter : JsonConverter<RgbColor>
    {
        public override RgbColor Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.String || !RgbColor.TryParse(reader.GetString(), out RgbColor color))
            {
                throw new JsonException("Cor inválida. Usa o formato #RRGGBB.");
            }

            return color;
        }

        public override void Write(Utf8JsonWriter writer, RgbColor value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value.ToString());
    }
}
