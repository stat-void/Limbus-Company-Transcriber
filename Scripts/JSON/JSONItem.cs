using System.Collections.Generic;
using System.Text;

namespace Void.LC.Tools.Transcriber.Scripts.JSON;

public class JSONItem
{
    public string BaseId { get; init; } = "";
    public required string Id { get; init; }
    public required byte[] Leading { get; init; }
    public required byte[] RawData { get; init; }
    public required byte[] Trailing { get; init; }
}

public record JSONItemChanges(ChangeType Type, string Id, string AfterId, string NewLeading, string NewRaw, string NewTrailing, List<string> Details)
{
    public override string ToString()
    {
        var sb = new StringBuilder();
        sb.Append($"[{Type}] ID: [{Id}]");

        if (Details.Count == 0)
            return sb.ToString();
        
        sb.Append("\n* ");
        sb.Append(string.Join("\n* ", Details));
        return sb.ToString();
    }
}