using XwaInstallerLibCore.Platform;

namespace XwaInstallerLibCore.Installer;

/// <summary>Script commands that create shell shortcuts.</summary>
internal sealed class ShortcutCommandHandler
{
    private readonly PackageInstallerContext _context;

    public ShortcutCommandHandler(PackageInstallerContext context)
    {
        _context = context;
    }

    public void CreateDesktopShortcut(string[] lineParts)
    {
        ScriptArgs.Require(lineParts, 5);

        string name = lineParts[1];

        // The name becomes a file name on the desktop and in the applications menu.
        if (name.IndexOfAny(['/', '\\']) >= 0)
        {
            throw new IOException($"The shortcut name '{name}' must not contain a path.");
        }

        // The target is made executable on Linux/macOS, so it gets the same check as
        // any other file the package touches.
        string target = _context.GetXwaFilename(lineParts[2]);

        ShortcutHelpers.CreateDesktopShortcut(name, _context.XwaDirectory, target, lineParts[3], lineParts[4]);
    }
}
