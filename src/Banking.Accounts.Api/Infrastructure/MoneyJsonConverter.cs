using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Banking.Accounts.Api.Infrastructure;

/// <summary>Writes every decimal in responses with exactly 2 decimals (999.0000 → 999.00, 1000 → 1000.00).</summary>
internal sealed class MoneyJsonConverter : JsonConverter<decimal>
{
    public override decimal Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.GetDecimal();

    public override void Write(Utf8JsonWriter writer, decimal value, JsonSerializerOptions options) =>
        writer.WriteRawValue(decimal.Round(value, 2, MidpointRounding.AwayFromZero).ToString("0.00", CultureInfo.InvariantCulture));
}
