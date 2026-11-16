namespace XwaInstallerLibCore.Installer;

/// <summary>Script commands that edit the lines of a text file.</summary>
/// <remarks>
/// Each command exists in a base form and an "…IfExist" form; the only difference
/// is the existence guard, which <see cref="TextFileCommand.Run"/> applies.
/// </remarks>
internal sealed class TextFileCommandHandler
{
    private readonly PackageInstallerContext _context;

    public TextFileCommandHandler(PackageInstallerContext context)
    {
        _context = context;
    }

    public void AppendLine(string[] lineParts, bool ifExist = false)
        => TextFileCommand.Run(lineParts, 3, ifExist, _context,
            (file, parts) => file.AppendLine(parts[2]));

    public void InsertLine(string[] lineParts, bool ifExist = false)
        => TextFileCommand.Run(lineParts, 4, ifExist, _context,
            (file, parts) => file.InsertLine(ScriptArgs.Index(parts[2], parts[0]), parts[3]));

    public void ReplaceLine(string[] lineParts, bool ifExist = false)
        => TextFileCommand.Run(lineParts, 4, ifExist, _context,
            (file, parts) => file.ReplaceLine(ScriptArgs.Index(parts[2], parts[0]), parts[3]));

    public void RemoveLineText(string[] lineParts, bool ifExist = false)
        => TextFileCommand.Run(lineParts, 3, ifExist, _context,
            (file, parts) => file.RemoveLineText(parts[2]));

    public void DeleteLine(string[] lineParts, bool ifExist = false)
        => TextFileCommand.Run(lineParts, 3, ifExist, _context,
            (file, parts) => file.DeleteLine(ScriptArgs.Index(parts[2], parts[0])));
}
