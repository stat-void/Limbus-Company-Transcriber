using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using Godot;

namespace Void.LC.Tools.Transcriber.Scripts.JSON;

public static class JSONArrayDiff
{
    public static FileArrayChanges Compare(string file, FileArray source, FileArray target)
    {
        var changes = new List<JSONItemChanges>();
        var sourceItems = AlignDuplicates(source.Items, target.Items);
        var sourceIds = sourceItems.Select(static i => i.Id).ToHashSet();
        var targetById = target.Items.ToDictionary(static t => t.Id);
        var ordered = StableIds(sourceItems, target.Items);

        foreach (var t in target.Items)
        {
            // Case 1 - An ID was completely deleted from the source
            if (!sourceIds.Contains(t.Id))
                changes.Add(new(ChangeType.Removed, t.Id, null, null, null, null, []));
        }

        string prev = null;
        foreach (var s in sourceItems)
        {
            // Case 2 - A new ID was added that should get copied into the target
            if (!targetById.TryGetValue(s.Id, out var t))
                changes.Add(WithContent(ChangeType.Added, s, prev, []));
            
            // Case 3 - An existing ID was moved somewhere else within its file
            else if (!ordered.Contains(s.Id))
                changes.Add(WithContent(ChangeType.Moved, s, prev, DetailsFor(t, s)));
            
            // Case 4 - An ID was matched, but the rest of the contents are not identical
            // Note that this ignores if line breaks are different
            else if (!SameText(s, t))
            {
                var details = DetailsFor(t, s);
                if (details.Count > 0)
                    changes.Add(WithContent(ChangeType.Modified, s, prev, details));
            }
            
            prev = s.Id;
        }
        var wrapperChanged = source.HasArray != target.HasArray;
        var newPrefix = wrapperChanged ? Encoding.UTF8.GetString(source.Prefix) : null;
        var newSuffix = wrapperChanged ? Encoding.UTF8.GetString(source.Suffix) : null;
        
        return new(file, newPrefix, newSuffix, changes);
    }

    public static byte[] Apply(FileArray target, FileArrayChanges diff, string newLine = null)
    {
        var relocated = diff.Changes
            .Where(d => d.Type is ChangeType.Removed or ChangeType.Moved)
            .Select(d => d.Id)
            .ToHashSet();
        
        var items = target.Items.Where(t => !relocated.Contains(t.Id)).ToList();

        foreach (var c in diff.Changes)
        {
            switch (c.Type)
            {
                case ChangeType.Modified:
                    var id = items.FindIndex(i => i.Id == c.Id);
                    items[id] = ToJSONItem(c, newLine);
                    break;
                case ChangeType.Added or ChangeType.Moved:
                    int idx = c.AfterId == null ? 0 : items.FindIndex(i => i.Id == c.AfterId) + 1;
                    items.Insert(idx, ToJSONItem(c, newLine));
                    break;
            }
        }

        byte[] pref;
        byte[] suff;

        if (diff.NewPrefix == null)
            pref = target.Prefix;
        else
        {
            var text = newLine == null
                ? diff.NewPrefix
                : diff.NewPrefix.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\n", newLine);
            pref = Encoding.UTF8.GetBytes(text);
        }

        if (diff.NewSuffix == null)
            suff = target.Suffix;
        else
        {
            var text = newLine == null
                ? diff.NewSuffix
                : diff.NewSuffix.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\n", newLine);
            suff = Encoding.UTF8.GetBytes(text);
        }

        return new FileArray { Prefix = pref, Suffix = suff, Items = items }.ToBytes();
    }

    /// <summary>
    /// Apply a diff, then recheck the custom language file against the source file to detect if there are any missing IDs to add them as well.
    /// </summary>
    public static byte[] ApplyToCustomFile(FileArray target, FileArrayChanges diff, FileArray source, string newLine = null)
    {
        var result = Apply(target, diff, newLine);
        var resultParsed = FileArray.Parse(result);
        var resultBaseIds = resultParsed.Items.Select(i => i.BaseId).ToHashSet();
        var missingItems = source.Items.Where(i => !resultBaseIds.Contains(i.BaseId)).ToList();

        if (missingItems.Count == 0)
            return result;

        // From this point, a second passthrough has to be made to make sure all missing data is also added
        var items = resultParsed.Items.ToList();

        foreach (var missingItem in missingItems)
        {
            var sourceIndex = source.Items.FindIndex(i => i.BaseId == missingItem.BaseId);
            string afterId = null;
            for (int i = sourceIndex - 1; i >= 0; i--)
            {
                var sourceId = source.Items[i].Id;
                if (items.Any(item => item.Id == sourceId))
                {
                    afterId = sourceId;
                    break;
                }
            }

            int idx = afterId == null ? 0 : items.FindIndex(i => i.Id == afterId) + 1;
            if (idx < 0)
                idx = items.Count;
            items.Insert(idx, missingItem);
        }

        return new FileArray
        {
            Prefix = resultParsed.Prefix,
            Suffix = resultParsed.Suffix,
            Items = items,
            HasArray = resultParsed.HasArray
        }.ToBytes();
    }

    private static bool SameText(JSONItem a, JSONItem b)
        => a.RawData.AsSpan().SequenceEqual(b.RawData)
        && a.Leading.AsSpan().SequenceEqual(b.Leading)
        && a.Trailing.AsSpan().SequenceEqual(b.Trailing);

    private static JSONItemChanges WithContent(ChangeType type, JSONItem ji, string afterID, List<string> details)
        => new(type, ji.Id, afterID,
            Encoding.UTF8.GetString(ji.Leading),
            Encoding.UTF8.GetString(ji.RawData),
            Encoding.UTF8.GetString(ji.Trailing),
            details);
        
    private static JSONItem ToJSONItem(JSONItemChanges c, string newLine)
    {
        var lead = c.NewLeading;
        var raw = c.NewRaw;
        var trail = c.NewTrailing;

        if (!string.IsNullOrWhiteSpace(newLine))
        {
            lead = lead.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", newLine);
            raw = raw.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", newLine);
            trail = trail.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", newLine);
        }

        return new()
        {
            Id = c.Id,
            Leading = Encoding.UTF8.GetBytes(lead),
            RawData = Encoding.UTF8.GetBytes(raw),
            Trailing = Encoding.UTF8.GetBytes(trail)
        };
    }

    
    /// <summary>
    /// Collection of ID values that don't move
    /// </summary>
    private static HashSet<string> StableIds(List<JSONItem> source, List<JSONItem> target)
    {
        var targetIdx = new Dictionary<string, int>();

        for (int i = 0; i < target.Count; i++)
        {
            var key = target[i].Id;
            targetIdx[key] = i;
        }

        var common = source.Select(i => i.Id).Where(targetIdx.ContainsKey).ToList();
        var seq = common.Select(id => targetIdx[id]).ToArray();
        var tails = new List<int>();
        var prev = new int[seq.Length];
        
        for (int i = 0; i < seq.Length; i++)
        {
            var low = 0;
            var high = tails.Count;
            while (low < high)
            {
                int med = (low+high) / 2;
                if (seq[tails[med]] < seq[i])
                    low = med + 1;
                else
                    high = med;
            }

            prev[i] = low > 0 ? tails[low-1] : -1;
            if (low == tails.Count)
                tails.Add(i);
            else
                tails[low] = i;
        }
        
        if (tails.Count == 0)
            return [];

        var res = new HashSet<string>();
        for (int i = tails[^1]; i >= 0; i = prev[i])
            res.Add(common[i]);
        
        return res;
    }

    private static List<JSONItem> AlignDuplicates(List<JSONItem> source, List<JSONItem> target)
    {
        var targetByBase = target.GroupBy(i => i.BaseId).ToDictionary(j => j.Key, j => j.ToList());
        var duplicates = source.GroupBy(i => i.BaseId)
            .Where(j => j.Count() > 1)
            .Select(j => j.Key)
            .Concat(targetByBase.Where(j => j.Value.Count > 1).Select(j => j.Key))
            .ToHashSet();
        if (duplicates.Count == 0)
            return source;
        
        var keys = new Dictionary<JSONItem, string>();
        var sourceDupes = source.Where(i => duplicates.Contains(i.BaseId)).GroupBy(i => i.BaseId);
        foreach (var group in sourceDupes)
        {
            var unmatched = targetByBase.GetValueOrDefault(group.Key, []).ToList();
            var pending = new List<JSONItem>();

            foreach (var grouping in group)
            {
                int i = unmatched.FindIndex(t => t.RawData.AsSpan().SequenceEqual(grouping.RawData));
                if (i < 0)
                {
                    pending.Add(grouping);
                    continue;
                }
                keys[grouping] = unmatched[i].Id;
                unmatched.RemoveAt(i);
            }

            for (int i = 0; i < pending.Count; i++)
                keys[pending[i]] = i < unmatched.Count
                    ? unmatched[i].Id
                    : $"{group.Key} (new #{i - unmatched.Count})";
        }

        return [.. source.Select(i => keys.TryGetValue(i, out var key)
            ? new JSONItem { Id = key, BaseId = i.BaseId, Leading = i.Leading, RawData = i.RawData, Trailing = i.Trailing }
            : i)];
    }

    private static List<string> DetailsFor(JSONItem oldItem, JSONItem newItem)
    {
        using var oldData = JsonDocument.Parse(oldItem.RawData);
        using var newData = JsonDocument.Parse(newItem.RawData);
        var details = new List<string>();
        
        DiffValues(oldData.RootElement, newData.RootElement, "", details);
        return details;
    }

    private static void DiffValues(JsonElement oldData, JsonElement newData, string path, List<string> details)
    {
        if (oldData.ValueKind is JsonValueKind.Object && newData.ValueKind is JsonValueKind.Object)
        {
            var oldNames = oldData.EnumerateObject().Select(p => p.Name).ToList();
            var newNames = newData.EnumerateObject().Select(path => path.Name).ToList();

            foreach (var name in oldNames.Except(newNames))
                details.Add($"Removed [{path}/{Escape(name)}]");
            
            foreach (var name in newNames)
            {
                if (oldNames.Contains(name))
                    DiffValues(oldData.GetProperty(name), newData.GetProperty(name), $"{path}/{Escape(name)}", details);
                else
                    details.Add($"Added [{path}/{Escape(name)}]: {newData.GetProperty(name).GetRawText()}");
            }

            if (!oldNames.Intersect(newNames).SequenceEqual(newNames.Intersect(oldNames)))
                details.Add($"Item property moved at [{(path == "" ? "/" : path)}]");
        }

        else if (oldData.ValueKind is JsonValueKind.Array && newData.ValueKind is JsonValueKind.Array)
        {
            int aSize = oldData.GetArrayLength();
            int bSize = newData.GetArrayLength();

            for (int i = 0; i < Math.Max(aSize, bSize); i++)
            {
                if (i >= bSize)
                    details.Add($"Removed [{path}/{i}]");
                else if (i >= aSize)
                    details.Add($"Added [{path}/{i}]: {newData[i].GetRawText()}");
                else
                    DiffValues(oldData[i], newData[i], $"{path}/{i}", details);
            }
        }

        else if (!JsonElement.DeepEquals(oldData, newData))
            details.Add($"Changed [{path}]:\n{oldData.GetRawText()} ->\n{newData.GetRawText()}");
    }

    private static string Escape(string name)
        => name.Replace("~", "~0").Replace("/", "~1");   
}