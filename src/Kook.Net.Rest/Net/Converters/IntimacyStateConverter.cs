using System.Text.Json;
using System.Text.Json.Serialization;

namespace Kook.Net.Converters;

internal class IntimacyStateConverter : JsonConverter<IntimacyState?>
{
    public override bool HandleNull => true;

    public override IntimacyState? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return null;

        // Preserve undocumented states without rejecting the entire friend list.
        int value = reader.GetInt32();
        return value == 0 ? null : (IntimacyState)value;
    }

    public override void Write(Utf8JsonWriter writer, IntimacyState? value, JsonSerializerOptions options) =>
        writer.WriteNumberValue((int)value.GetValueOrDefault());
}
