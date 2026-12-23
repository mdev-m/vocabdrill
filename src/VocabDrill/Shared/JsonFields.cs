using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace VocabDrill;

internal static class JsonFields
{
    internal static T? ParseObject<T>(ReadOnlyMemory<byte> bytes, Func<JsonElement, T?> parse)
        where T : class
    {
        try
        {
            using var document = JsonDocument.Parse(bytes);
            return document.RootElement.ValueKind == JsonValueKind.Object ? parse(document.RootElement) : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    internal static bool TryGetString(JsonElement element, string name, [NotNullWhen(true)] out string? value)
    {
        value = null;
        if (!element.TryGetProperty(name, out var property) || property.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        try
        {
            value = property.GetString()!;
        }
        catch (InvalidOperationException)
        {
            return false;
        }

        return true;
    }

    internal static bool TryGetOptionalString(JsonElement element, string name, string valueWhenMissing, [NotNullWhen(true)] out string? value)
    {
        value = valueWhenMissing;
        return !element.TryGetProperty(name, out _)
            || TryGetString(element, name, out value);
    }

    internal static bool TryGetOptionalBoolean(JsonElement element, string name, bool valueWhenMissing, out bool value)
    {
        value = valueWhenMissing;
        if (!element.TryGetProperty(name, out var property))
        {
            return true;
        }

        value = property.ValueKind == JsonValueKind.True;
        return property.ValueKind is JsonValueKind.True or JsonValueKind.False;
    }

    internal static bool TryGetInt32InRange(JsonElement element, string name, int minimum, int maximum, out int value)
    {
        value = 0;
        return element.TryGetProperty(name, out var property)
            && property.ValueKind == JsonValueKind.Number
            && property.TryGetInt32(out value)
            && value >= minimum
            && value <= maximum;
    }

    internal static bool TryGetOptionalInt32InRange(JsonElement element, string name, int minimum, int maximum, int valueWhenMissing, out int value)
    {
        value = valueWhenMissing;
        return !element.TryGetProperty(name, out _)
            || TryGetInt32InRange(element, name, minimum, maximum, out value);
    }

    internal static bool TryGetInt64InRange(JsonElement element, string name, long minimum, long maximum, out long value)
    {
        value = 0;
        return element.TryGetProperty(name, out var property)
            && TryGetInt64InRange(property, minimum, maximum, out value);
    }

    internal static bool TryGetInt64InRange(JsonElement property, long minimum, long maximum, out long value)
    {
        value = 0;
        return property.ValueKind == JsonValueKind.Number
            && property.TryGetInt64(out value)
            && value >= minimum
            && value <= maximum;
    }
}
