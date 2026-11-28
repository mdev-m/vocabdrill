using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace VocabDrill;

internal static class JsonFields
{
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

    internal static bool TryGetInt32InRange(JsonElement element, string name, int minimum, int maximum, out int value)
    {
        value = 0;
        return element.TryGetProperty(name, out var property)
            && property.ValueKind == JsonValueKind.Number
            && property.TryGetInt32(out value)
            && value >= minimum
            && value <= maximum;
    }

    internal static bool TryGetInt64InRange(JsonElement element, string name, long minimum, long maximum, out long value)
    {
        value = 0;
        return element.TryGetProperty(name, out var property)
            && property.ValueKind == JsonValueKind.Number
            && property.TryGetInt64(out value)
            && value >= minimum
            && value <= maximum;
    }
}
