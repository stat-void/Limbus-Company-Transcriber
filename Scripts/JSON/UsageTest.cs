using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace Void.LC.Tools.Transcriber.Scripts.JSON;


public class UsageTest
{
    public void Test(List<string> paths)
    {
        /*var diffs = new ConcurrentBag<FileArrayChanges>();

        Parallel.ForEach(paths, relativePath =>
        {
            var srcBytes = File.ReadAllBytes(Path.Combine(sourceRoot, relativePath));
            var trgBytes = File.ReadAllBytes(Path.Combine(targetRoot, relativePath));
            var source = FileArray.Parse(srcBytes);
            var target = FileArray.Parse(trgBytes);
            var diff = JSONArrayDiff.Compare(relativePath, source, target);
            if (!diff.IsEmpty)
                diffs.Add(diff);
        });

        File.WriteAllText("diffs.json", JsonSerializer.Serialize(diffs, new JsonSerializerOptions {WriteIndented = true}));

        // Later, review / filter diffs.json, then
        foreach (var diff in JsonSerializer.Deserialize<List<FileArrayChanges>>(File.ReadAllText("diffs.json"))!)
        {
            var path = Path.Combine(targetRoot, diff.File);
            File.WriteAllBytes(path, JSONArrayDiff.Apply(FileArray.Parse(File.ReadAllBytes(path)), diff));
        }*/
    }

}