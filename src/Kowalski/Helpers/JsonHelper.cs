using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

namespace Kowalski.Helpers
{
    public static class JsonHelper
    {
        public static object? ToObject(this JsonElement element) => element.ValueKind switch
        {
            JsonValueKind.Object => element.EnumerateObject()
                .ToDictionary(
                    p => p.Name,
                    p => ToObject(p.Value)
                ),

            JsonValueKind.Array => element.EnumerateArray()
                .Select(ToObject)
                .ToList(),

            JsonValueKind.String => element.GetString(),

            JsonValueKind.Number => element.TryGetInt64(out var l)
                ? l
                : element.GetDouble(),

            JsonValueKind.True => true,

            JsonValueKind.False => false,

            JsonValueKind.Null => null,

            _ => throw new NotSupportedException(
                $"Unsupported JSON kind: {element.ValueKind}")
        };
    }
}
