using System.Text.RegularExpressions;

namespace LiveKit.TestSupport;

/// <summary>
/// The container images of the integration tests, read by stage name from test-images/Dockerfile,
/// which Dependabot keeps current. Linked into LivekitApi.Tests and LivekitRtc.Tests, which copy
/// the Dockerfile to their output.
/// </summary>
internal static class TestImages
{
    public const string RelativePath = "test-images/Dockerfile";

    private static readonly Regex FromLine = new(
        @"^\s*FROM\s+(?<image>\S+)\s+AS\s+(?<stage>\S+)\s*$",
        RegexOptions.IgnoreCase
    );

    private static readonly Lazy<IReadOnlyDictionary<string, string>> Stages = new(() =>
    {
        var path = Path.Combine(AppContext.BaseDirectory, RelativePath);
        return Parse(File.ReadAllLines(path), path);
    });

    /// <summary>Every stage of the Dockerfile, stage name to image.</summary>
    public static IReadOnlyDictionary<string, string> All => Stages.Value;

    /// <summary>The image of the stage <paramref name="stage"/>.</summary>
    public static string Get(string stage) =>
        All.TryGetValue(stage, out var image)
            ? image
            : throw new InvalidOperationException(
                $"{RelativePath} has no stage named '{stage}' (FROM <image> AS {stage})"
            );

    /// <summary>
    /// Reads the FROM lines of a Dockerfile. Every FROM line must name its stage, once.
    /// </summary>
    public static IReadOnlyDictionary<string, string> Parse(
        IEnumerable<string> lines,
        string source
    )
    {
        var stages = new Dictionary<string, string>();
        var lineNumber = 0;
        foreach (var line in lines)
        {
            lineNumber++;
            var trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith('#'))
                continue;
            var match = FromLine.Match(line);
            if (!match.Success)
                throw new InvalidOperationException(
                    $"{source}:{lineNumber}: expected 'FROM <image> AS <stage>', got '{trimmed}'"
                );
            var stage = match.Groups["stage"].Value;
            if (!stages.TryAdd(stage, match.Groups["image"].Value))
                throw new InvalidOperationException(
                    $"{source}:{lineNumber}: stage '{stage}' is defined twice"
                );
        }
        return stages;
    }
}
