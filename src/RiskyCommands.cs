using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace FingerprintApproval;

internal sealed class RiskyCommands
{
    private readonly Regex[] _patterns;

    private RiskyCommands(Regex[] patterns) => _patterns = patterns;

    public static RiskyCommands Load(string path)
    {
        var patterns = File.ReadAllLines(path)
            .Select(line => line.Trim())
            .Where(line => line.Length > 0 && !line.StartsWith("#"))
            .Select(line => new Regex(line,
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Singleline,
                TimeSpan.FromSeconds(1)))
            .ToArray();
        if (patterns.Length == 0)
            throw new InvalidDataException("risky-commands.txt has no patterns.");
        return new RiskyCommands(patterns);
    }

    public bool Match(string command) => _patterns.Any(p => p.IsMatch(command));
}
