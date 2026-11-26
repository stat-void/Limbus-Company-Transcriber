using System.Collections.Generic;

namespace Void.LC.Tools.Transcriber.Scripts.JSON;

public class JSONItem
{
    public required string Id { get; init; }
    public required byte[] Leading { get; init; }
    public required byte[] RawData { get; init; }
    public required byte[] Trailing { get; init; }
}

public record JSONItemChanges(ChangeType Type, string Id, string AfterId, string NewLeading, string NewRaw, string NewTrailing, List<string> Details);