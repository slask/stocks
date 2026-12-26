using System.Text.Json;
using System.Text.Json.Serialization;
using Stocks.QtySync.Gomag.Responses;

namespace Stocks.QtySync.Gomag.Serialization;

/// <summary>
/// Reads a list that may arrive as an array or as an object keyed by id.
/// Anything else (null, empty string, false) is read as an empty list.
/// </summary>
internal sealed class KeyedListConverter<T> : JsonConverter<List<T>>
{
    public override bool HandleNull => true;

    public override List<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        var root = document.RootElement;

        IEnumerable<JsonElement> elements = root.ValueKind switch
        {
            JsonValueKind.Array => root.EnumerateArray(),
            JsonValueKind.Object => root.EnumerateObject().Select(property => property.Value),
            _ => []
        };

        return elements.Select(element => element.Deserialize<T>(options)!).ToList();
    }

    public override void Write(Utf8JsonWriter writer, List<T> value, JsonSerializerOptions options)
    {
        writer.WriteStartArray();
        foreach (var item in value)
            JsonSerializer.Serialize(writer, item, options);
        writer.WriteEndArray();
    }
}

/// <summary>Reads an object as a dictionary. Gomag sends an empty array when there are no entries.</summary>
internal sealed class KeyedDictionaryConverter<T> : JsonConverter<Dictionary<string, T>>
{
    public override bool HandleNull => true;

    public override Dictionary<string, T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        var root = document.RootElement;

        return root.ValueKind == JsonValueKind.Object
            ? root.EnumerateObject().ToDictionary(property => property.Name, property => property.Value.Deserialize<T>(options)!)
            : [];
    }

    public override void Write(Utf8JsonWriter writer, Dictionary<string, T> value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        foreach (var (key, item) in value)
        {
            writer.WritePropertyName(key);
            JsonSerializer.Serialize(writer, item, options);
        }
        writer.WriteEndObject();
    }
}

/// <summary>Reads an object, or null when Gomag sends an empty string or array instead.</summary>
internal sealed class ObjectOrEmptyConverter<T> : JsonConverter<T> where T : class
{
    public override T? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        return document.RootElement.ValueKind == JsonValueKind.Object
            ? document.RootElement.Deserialize<T>(options)
            : null;
    }

    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, value, options);
}

/// <summary>Reads either a single string or a list of strings.</summary>
internal sealed class StringOrListConverter : JsonConverter<List<string>>
{
    public override bool HandleNull => true;

    public override List<string> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.StartArray)
            return JsonSerializer.Deserialize<string[]>(ref reader, options)!.ToList();

        var single = Scalar.Read(ref reader);
        return single is null ? [] : [single];
    }

    public override void Write(Utf8JsonWriter writer, List<string> value, JsonSerializerOptions options)
    {
        writer.WriteStartArray();
        foreach (var item in value)
            writer.WriteStringValue(item);
        writer.WriteEndArray();
    }
}

/// <summary>
/// Reads the "data" field of the inventory response. The documented sample wraps the items
/// in an object with an empty key: { "": [ ... ] }.
/// </summary>
internal sealed class InventoryItemsConverter : JsonConverter<List<InventoryItemResponse>>
{
    public override bool HandleNull => true;

    public override List<InventoryItemResponse> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        var items = new List<InventoryItemResponse>();
        Collect(document.RootElement, items, options);
        return items;
    }

    private static void Collect(JsonElement element, List<InventoryItemResponse> items, JsonSerializerOptions options)
    {
        if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var child in element.EnumerateArray())
                Collect(child, items, options);
        }
        else if (element.ValueKind == JsonValueKind.Object)
        {
            if (element.TryGetProperty("sku", out _) || element.TryGetProperty("status", out _))
                items.Add(element.Deserialize<InventoryItemResponse>(options)!);
            else
                foreach (var property in element.EnumerateObject())
                    Collect(property.Value, items, options);
        }
    }

    public override void Write(Utf8JsonWriter writer, List<InventoryItemResponse> value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, value, options);
}
