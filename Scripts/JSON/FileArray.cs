using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using Godot;

namespace Void.LC.Tools.Transcriber.Scripts.JSON;

public class FileArray
{
    public required byte[] Prefix { get; init; }
    public required byte[] Suffix { get; init; }
    public required List<JSONItem> Items { get; init; }

    public bool HasArray { get; init; } = true;

    private const string ARRAY_ID = "dataList";

    /// <summary>
    /// Take this FileArray and return it with new line breaks so comparison against two files can properly match
    /// </summary>
    public FileArray ConvertLineBreak(string newBreak)
    {
        return new()
        {
            Prefix = ConvertNewLines(Prefix, newBreak),
            Suffix = ConvertNewLines(Suffix, newBreak),
            Items = [.. Items.Select(i => new JSONItem
            {
                BaseId = i.BaseId,
                Id = i.Id,
                Leading = ConvertNewLines(i.Leading, newBreak),
                RawData = ConvertNewLines(i.RawData, newBreak),
                Trailing = ConvertNewLines(i.Trailing, newBreak)
            })],
            HasArray = HasArray
        };
    }

    /// <summary>
    /// Convert the contents of the text into a byte array that is written into a new file
    /// </summary>
    public byte[] ToBytes()
    {
        var ms = new MemoryStream();

        ms.Write(Prefix);

        for (int i = 0; i < Items.Count; i++)
        {
            // Write the ending of the previous element before moving to the new item
            if (i > 0)
            {
                ms.Write(Items[i-1].Trailing);
                ms.WriteByte((byte)',');
            }

            // Write the prefix and actual contents
            ms.Write(Items[i].Leading);
            ms.Write(Items[i].RawData);
        }

        ms.Write(Suffix);

        return ms.ToArray();
    }

    public static FileArray Parse(byte[] bytes)
    {
        // UTF-8 encoding indication byte-order mark
        // Might be unnecessary considering that the game files aren't marked as UTF-8 BOM
        var bom = bytes.AsSpan().StartsWith((ReadOnlySpan<byte>)[0xEF, 0xBB, 0xBF]) ? 3 : 0;
        var json = bytes.AsMemory(bom);

        List<string> baseIds, ids = [];
        using (var doc = JsonDocument.Parse(json))
        {
            if (!doc.RootElement.TryGetProperty(ARRAY_ID, out var list) || list.ValueKind != JsonValueKind.Array)
                return new FileArray { Prefix = bytes, Suffix = [], Items = [], HasArray = false};

            baseIds = [.. list.EnumerateArray().Select(i => GetId(i) ?? "(no id)")];
            var existingIds = new Dictionary<string, int>();
            ids = [.. baseIds.Select(id =>
            {
                int n = existingIds[id] = existingIds.GetValueOrDefault(id, -1) + 1;
                return n == 0 ? id : $"{id} (#{n})";
            })];
        }
        
        var reader = new Utf8JsonReader(json.Span);
        if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
            throw new FormatException("Incorrect JSON contents - The overall property is not an object, or not UTF-8 compliant");
        
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName && !reader.ValueTextEquals(ARRAY_ID))
        {
            reader.Read();
            reader.Skip();
        }

        if (reader.TokenType != JsonTokenType.PropertyName || !reader.Read() || reader.TokenType != JsonTokenType.StartArray)
            throw new FormatException($"Incorrect JSON contents - the property does not have a 'dataList' array key-value inside it");

        var prefixEnd = bom + (int)reader.BytesConsumed;
        var spans = new List<(int start, int end)>();

        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            var start = bom + (int)reader.TokenStartIndex;
            reader.Skip();
            spans.Add((start, bom + (int) reader.BytesConsumed));
        }

        var items = new List<JSONItem>(spans.Count);
        int leadingStart = prefixEnd;

        for (int i = 0; i < spans.Count; i++)
        {
            var (start, end) = spans[i];

            int comma = i+1 < spans.Count
                ? Array.IndexOf(bytes, (byte)',', end)
                : end;
            
            var item = new JSONItem()
            {
                BaseId = baseIds[i],
                Id = ids[i],
                Leading = bytes[leadingStart..start],
                RawData = bytes[start..end],
                Trailing = bytes[end..comma]
            };

            items.Add(item);
            leadingStart = comma + 1;
        }

        var file = new FileArray
        {
            Prefix = bytes[..prefixEnd],
            Suffix = bytes[(spans.Count > 0 ? spans[^1].end : prefixEnd)..],
            Items = items
        };

        if (!file.ToBytes().AsSpan().SequenceEqual(bytes))
            throw new InvalidOperationException("There was an issue with the segmentation process");
        
        return file;
    }


    private static string GetId(JsonElement e)
    {
        if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty("id", out var id))
            return null;
        

        //var id = e.GetProperty("id");
        return id.ValueKind == JsonValueKind.String ? id.GetString() : id.GetRawText();
    }

    private static byte[] ConvertNewLines(byte[] bytes, string newBreak)
    {
        // Convert Windows/Mac line breaks to Unix, then the final result into the new line break
        var updatedText = Encoding.UTF8.GetString(bytes)
            .Replace("\r\n", "\n")
            .Replace("\r", "\n")
            .Replace("\n", newBreak);

        return Encoding.UTF8.GetBytes(updatedText);
    }
}

public record FileArrayChanges(string File, string NewPrefix, string NewSuffix, List<JSONItemChanges> Changes)
{
    public bool IsEmpty
        => NewPrefix == null 
        && NewSuffix == null 
        && Changes.Count == 0;
}