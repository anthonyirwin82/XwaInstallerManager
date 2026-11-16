namespace XwaInstallerLibCore.Installer;

/// <summary>Script commands that edit XWA ini/style configuration files.</summary>
internal sealed class IniCommandHandler
{
    private readonly PackageInstallerContext _context;

    public IniCommandHandler(PackageInstallerContext context)
    {
        _context = context;
    }

    public void SetConfigLine(string[] lineParts)
    {
        ScriptArgs.Require(lineParts, 4);
        _context.GetOrAddConfigFile(lineParts[1]).Sections[string.Empty].SetKeyValueInLines(lineParts[2], lineParts[3]);
    }

    public void SetConfigSectionLine(string[] lineParts)
    {
        ScriptArgs.Require(lineParts, 5);

        XwaIniFile file = _context.GetOrAddConfigFile(lineParts[1]);
        string section = lineParts[2];
        file.CreateSectionIfNotExists(section);
        file.Sections[section].SetKeyValueInLines(lineParts[3], lineParts[4]);
    }

    public void ClearSection(string[] lineParts)
    {
        ScriptArgs.Require(lineParts, 3);
        _context.GetOrAddConfigFile(lineParts[1]).Sections.Remove(lineParts[2]);
    }

    public void CopySection(string[] lineParts)
    {
        ScriptArgs.Require(lineParts, 4);

        string source = lineParts[1];
        string destination = lineParts[3];
        XwaIniFile file = _context.GetOrAddConfigFile(lineParts[2]);

        if (!file.Sections.TryGetValue(source, out XwaIniSection? section))
        {
            return;
        }

        file.ClearSectionLines(destination, true);

        foreach (string line in section.Lines)
        {
            file.Sections[destination].Lines.Add(line);
        }
    }

    public void AddSectionLine(string[] lineParts)
    {
        ScriptArgs.Require(lineParts, 4);

        XwaIniFile file = _context.GetOrAddConfigFile(lineParts[1]);
        string section = lineParts[2];
        file.CreateSectionIfNotExists(section);
        file.Sections[section].Lines.Add(lineParts[3]);
    }

    public void RemoveSectionLinesBeginningWith(string[] lineParts)
    {
        ScriptArgs.Require(lineParts, 4);

        string section = lineParts[2];
        string prefix = lineParts[3];

        if (!_context.GetOrAddConfigFile(lineParts[1]).Sections.TryGetValue(section, out XwaIniSection? entry))
        {
            return;
        }

        List<string> kept = entry.Lines
            .Where(line => !line.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            .ToList();

        entry.Lines.Clear();

        foreach (string line in kept)
        {
            entry.Lines.Add(line);
        }
    }
}
