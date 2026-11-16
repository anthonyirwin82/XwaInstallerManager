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
        ShortcutHelpers.CreateDesktopShortcut(lineParts[1], _context.XwaDirectory, lineParts[2], lineParts[3], lineParts[4]);
    }
}
