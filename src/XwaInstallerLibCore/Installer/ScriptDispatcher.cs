using System.Globalization;

namespace XwaInstallerLibCore.Installer;

/// <summary>Everything a script command may touch, without ambient statics.</summary>
internal sealed class PackageInstallerServices
{
    public PackageInstallerServices(
        PackageInstallerContext context,
        DirectoryCommandHandler directories,
        TextFileCommandHandler textFiles,
        IniCommandHandler iniFiles,
        FileCommandHandler files,
        ShortcutCommandHandler shortcuts)
    {
        Context = context;
        Directories = directories;
        TextFiles = textFiles;
        IniFiles = iniFiles;
        Files = files;
        Shortcuts = shortcuts;
    }

    public PackageInstallerContext Context { get; }

    public DirectoryCommandHandler Directories { get; }

    public TextFileCommandHandler TextFiles { get; }

    public IniCommandHandler IniFiles { get; }

    public FileCommandHandler Files { get; }

    public ShortcutCommandHandler Shortcuts { get; }
}

/// <summary>
/// Runs the lines of a <c>script.nsi</c> file by looking each command name up in a
/// dispatch table.
/// </summary>
/// <remarks>
/// Replaces the thirty-case <c>switch</c> in <c>PackageInstaller</c>. Each command
/// is validated and exception messages carry the offending script line, and an
/// unknown command is logged and skipped instead of silently disappearing.
/// </remarks>
internal sealed class ScriptDispatcher
{
    private readonly PackageInstallerServices _services;
    private readonly IInstallerLog _log;
    private readonly IReadOnlyDictionary<string, byte[]> _patchFiles;
    private readonly Dictionary<string, Action<string[]>> _commands;

    public ScriptDispatcher(
        PackageInstallerServices services,
        IInstallerLog log,
        IReadOnlyDictionary<string, byte[]> patchFiles,
        bool createDesktopShortcuts)
    {
        _services = services;
        _log = log;
        _patchFiles = patchFiles;

        _commands = new Dictionary<string, Action<string[]>>(StringComparer.Ordinal)
        {
            ["CreateDirectory"] = services.Directories.CreateDirectory,
            ["RenameDirectory"] = services.Directories.RenameDirectory,
            ["ReplaceDirectory"] = services.Directories.ReplaceDirectory,
            ["CopyDirectory"] = services.Directories.CopyDirectory,
            ["DeleteDirectory"] = services.Directories.DeleteDirectory,
            ["ApplyPatch"] = parts => services.Files.ApplyPatch(parts, _patchFiles),
            ["AppendLine"] = parts => services.TextFiles.AppendLine(parts),
            ["AppendLineIfExist"] = parts => services.TextFiles.AppendLine(parts, ifExist: true),
            ["InsertLine"] = parts => services.TextFiles.InsertLine(parts),
            ["InsertLineIfExist"] = parts => services.TextFiles.InsertLine(parts, ifExist: true),
            ["ReplaceLine"] = parts => services.TextFiles.ReplaceLine(parts),
            ["ReplaceLineIfExist"] = parts => services.TextFiles.ReplaceLine(parts, ifExist: true),
            ["RemoveLineText"] = parts => services.TextFiles.RemoveLineText(parts),
            ["RemoveLineTextIfExist"] = parts => services.TextFiles.RemoveLineText(parts, ifExist: true),
            ["DeleteLine"] = parts => services.TextFiles.DeleteLine(parts),
            ["DeleteLineIfExist"] = parts => services.TextFiles.DeleteLine(parts, ifExist: true),
            ["SetConfigLine"] = services.IniFiles.SetConfigLine,
            ["SetConfigSectionLine"] = services.IniFiles.SetConfigSectionLine,
            ["ClearSection"] = services.IniFiles.ClearSection,
            ["CopySection"] = services.IniFiles.CopySection,
            ["AddSectionLine"] = services.IniFiles.AddSectionLine,
            ["RemoveSectionLinesBeginningWith"] = services.IniFiles.RemoveSectionLinesBeginningWith,
            ["RenameFile"] = services.Files.RenameFile,
            ["CopyFile"] = services.Files.CopyFile,
            ["DeleteFile"] = services.Files.DeleteFile,
            ["CopyFilesWithExtension"] = services.Files.CopyFilesWithExtension,
            ["MoveFilesWithExtension"] = services.Files.MoveFilesWithExtension,
            ["DeleteFilesWithExtension"] = services.Files.DeleteFilesWithExtension,
        };

        if (createDesktopShortcuts)
        {
            _commands["CreateDesktopShortcut"] = services.Shortcuts.CreateDesktopShortcut;
        }
    }

    public void Run(IReadOnlyList<string> scriptLines)
    {
        if (scriptLines.Count == 0)
        {
            return;
        }

        _log.AddText("Script progress");

        for (int i = 0; i < scriptLines.Count; i++)
        {
            string line = scriptLines[i];
            _log.UpdateLastProgress("Script", i, scriptLines.Count);

            string[] parts = Helpers.ParseLine(line);

            if (parts.Length == 0)
            {
                _log.AddText(string.Create(CultureInfo.InvariantCulture, $"Script line {i + 1} is empty; skipped."));
                continue;
            }

            Execute(parts, i, line);
        }

        _log.UpdateLastProgress("Script", scriptLines.Count, scriptLines.Count);
        _log.RemoveLastItem();
    }

    private void Execute(string[] parts, int index, string line)
    {
        if (!_commands.TryGetValue(parts[0], out Action<string[]>? command))
        {
            // Unknown commands used to be dropped without a trace; log instead so a
            // typo in script.nsi is visible.
            _log.AddText(string.Create(CultureInfo.InvariantCulture, $"Unknown script command '{parts[0]}' on line {index + 1}; skipped."));
            return;
        }

        try
        {
            command(parts);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            throw new InvalidOperationException(
                string.Create(CultureInfo.InvariantCulture, $"Script line {index + 1} '{line}' failed: {ex.Message}"),
                ex);
        }
    }
}
