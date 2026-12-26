using System.Text.Json;
using System.Text.Json.Serialization;

namespace Stocks.QtySync.Gomag.Serialization;

internal static class GomagJson
{
    public static readonly JsonSerializerOptions Request = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static readonly JsonSerializerOptions Response = new(JsonSerializerDefaults.Web)
    {
        Converters =
        {
            new LenientStringConverter(),
            new LenientDecimalConverter(),
            new LenientIntConverter(),
            new LenientBoolConverter(),
            new LenientDateTimeConverter()
        }
    };
}
