using System.Text.RegularExpressions;
using XwaInstallerLibCore.Platform;

namespace XwaInstallerLibCore;

/// <summary>
/// Evaluates the setup requirements a package declares before installing.
/// </summary>
/// <remarks>
/// All the "read the lines, then check any/all of them" methods reduce to one
/// shape: pick a predicate (equality or regex), pick all-or-any, and optionally
/// negate. The table below is the only place that mapping lives.
/// </remarks>
public static class SetupRequirementExtensions
{
    private const RegexOptions RegexOptionsIgnoreCase =
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    public static bool IsValid(this SetupRequirement requirement, string folder)
    {
        if (!Directory.Exists(folder))
        {
            return false;
        }

        return requirement.Method switch
        {
            SetupRequirementMethod.FileMustExist => CheckFileMustExist(requirement, folder),
            SetupRequirementMethod.FileMustNotExist => CheckFileMustNotExist(requirement, folder),
            SetupRequirementMethod.AllLinesMustExist => CheckLines(requirement, folder, LineMatch.Exact, LineQuantifier.All, negate: false),
            SetupRequirementMethod.AllLinesMustNotExist => CheckLines(requirement, folder, LineMatch.Exact, LineQuantifier.All, negate: true),
            SetupRequirementMethod.OneLineMustExist => CheckLines(requirement, folder, LineMatch.Exact, LineQuantifier.Any, negate: false),
            SetupRequirementMethod.OneLineMustNotExist => CheckLines(requirement, folder, LineMatch.Exact, LineQuantifier.Any, negate: true),
            SetupRequirementMethod.AllLinesMustMatch => CheckLines(requirement, folder, LineMatch.Regex, LineQuantifier.All, negate: false),
            SetupRequirementMethod.AllLinesMustNotMatch => CheckLines(requirement, folder, LineMatch.Regex, LineQuantifier.All, negate: true),
            SetupRequirementMethod.OneLineMustMatch => CheckLines(requirement, folder, LineMatch.Regex, LineQuantifier.Any, negate: false),
            SetupRequirementMethod.OneLineMustNotMatch => CheckLines(requirement, folder, LineMatch.Regex, LineQuantifier.Any, negate: true),
            _ => false
        };
    }

    private static bool CheckFileMustExist(SetupRequirement requirement, string folder)
    {
        return File.Exists(Path.Combine(folder, requirement.FileName));
    }

    private static bool CheckFileMustNotExist(SetupRequirement requirement, string folder)
    {
        return !File.Exists(Path.Combine(folder, requirement.FileName));
    }

    /// <summary>
    /// Reads <see cref="SetupRequirement.FileName"/> and applies the requested
    /// predicate. A missing or empty file counts as "no lines", which makes a
    /// positive check fail and a negated check pass — the same behaviour the ten
    /// hand-written copies had.
    /// </summary>
    private static bool CheckLines(
        SetupRequirement requirement,
        string folder,
        LineMatch match,
        LineQuantifier quantifier,
        bool negate)
    {
        if (requirement.Parameters.Count == 0)
        {
            return true;
        }

        string path = Path.Combine(folder, requirement.FileName);
        string[] lines = File.Exists(path) ? File.ReadAllLines(path, Encodings.Windows1252) : Array.Empty<string>();

        bool matched = quantifier == LineQuantifier.All
            ? requirement.Parameters.All(parameter => AnyLineMatches(lines, parameter, match))
            : requirement.Parameters.Any(parameter => AnyLineMatches(lines, parameter, match));

        return negate ? !matched : matched;
    }

    private static bool AnyLineMatches(string[] lines, string parameter, LineMatch match)
    {
        if (match == LineMatch.Exact)
        {
            return lines.Contains(parameter, StringComparer.OrdinalIgnoreCase);
        }

        Regex regex;

        try
        {
            regex = new Regex(parameter, RegexOptionsIgnoreCase);
        }
        catch
        {
            // An invalid pattern never matches.
            return false;
        }

        return lines.Any(regex.IsMatch);
    }

    private enum LineMatch
    {
        Exact,
        Regex
    }

    private enum LineQuantifier
    {
        All,
        Any
    }
}
