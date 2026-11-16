using System.Globalization;

namespace XwaInstallerLibCore.Installer;

/// <summary>
/// Helpers shared by every script-command handler.
/// </summary>
/// <remarks>
/// The old <c>PackageInstaller</c> repeated <c>if (lineParts.Length != n) throw
/// new InvalidOperationException();</c> in front of all thirty command methods, and
/// each of the five "…IfExist" variants was a byte-for-byte copy of its base apart
/// from one <see cref="File.Exists(string)"/> guard. These helpers collapse that.
/// </remarks>
internal static class ScriptArgs
{
    /// <summary>Requires exactly <paramref name="count"/> parts.</summary>
    public static void Require(string[] lineParts, int count)
    {
        if (lineParts.Length != count)
        {
            throw new InvalidOperationException(
                $"Command '{lineParts[0]}' expects {count - 1} argument(s), got {lineParts.Length - 1}.");
        }
    }

    /// <summary>Parses a 1-based-safe line index from the script (invariant culture).</summary>
    public static int Index(string value, string command)
    {
        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int index))
        {
            throw new InvalidOperationException($"Command '{command}' has a non-numeric line index '{value}'.");
        }

        return index;
    }

    /// <summary>Normalises an extension argument so it always starts with a dot.</summary>
    public static string Extension(string value)
        => value.StartsWith('.') ? value : "." + value;
}

/// <summary>
/// Applies a command to one of the package's text files, optionally only when the
/// target file already exists on disk.
/// </summary>
internal static class TextFileCommand
{
    /// <summary>
    /// Runs <paramref name="apply"/> against the text file named by
    /// <paramref name="lineParts"/>[1], after checking the argument count.
    /// </summary>
    public static void Run(string[] lineParts, int count, bool ifExist, PackageInstallerContext context, Action<PatcherTextFile, string[]> apply)
    {
        ScriptArgs.Require(lineParts, count);

        string filename = lineParts[1];

        if (ifExist && !File.Exists(context.GetXwaFilename(filename)))
        {
            return;
        }

        apply(context.GetOrAddTextFile(filename), lineParts);
    }
}
