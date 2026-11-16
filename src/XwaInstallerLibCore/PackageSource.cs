using System.IO.Compression;

namespace XwaInstallerLibCore;

/// <summary>
/// Reads package content that may live either in a zip archive or in a loose
/// folder, behind one interface.
/// </summary>
/// <remarks>
/// The "is this a real file or a directory entry" rule used to be re-implemented
/// in five places (Helpers, both windows, and <c>PackageInstaller</c>). Everything
/// that reads package content should go through this type instead of touching
/// <see cref="MainCore.PackageArchive"/> / <see cref="MainCore.PackagePath"/>.
/// </remarks>
public interface IPackageSource
{
    /// <summary>True when package content is available at all.</summary>
    bool IsAvailable { get; }

    /// <summary>True when at least one entry named <paramref name="relativePath"/> exists.</summary>
    bool Exists(string relativePath);

    /// <summary>Opens an entry for reading. Throws when it does not exist.</summary>
    Stream OpenRead(string relativePath);

    /// <summary>Reads an entry as text, or null when it does not exist.</summary>
    string? ReadAllText(string relativePath);

    /// <summary>Opens an entry as a <see cref="ZipArchive"/>. Throws when it does not exist.</summary>
    ZipArchive OpenZip(string relativePath);

    /// <summary>
    /// All file entries of the package: the archive's entries when there is an
    /// archive, otherwise the files in the package folder. Null when no archive
    /// backing exists (the folder case is not enumerated for this property).
    /// </summary>
    IReadOnlyList<ZipArchiveEntry>? Entries { get; }

    /// <summary>Finds a raw entry (no copy) by name, or null.</summary>
    ZipArchiveEntry? FindEntry(string relativePath);
}

/// <summary>
/// Factory for the <see cref="IPackageSource"/> that matches the ambient package
/// state on <see cref="MainCore"/>.
/// </summary>
public static class PackageSource
{
    /// <summary>
    /// Returns a source for the current <see cref="MainCore"/> package. This is the
    /// only place that reads those statics; callers receive the result as a
    /// parameter so installer code stays free of ambient state.
    /// </summary>
    public static IPackageSource FromMainCore() => From(MainCore.PackagePath, MainCore.PackageArchive);

    /// <summary>
    /// Builds a source for a package root and an optional inner archive.
    /// </summary>
    /// <remarks>
    /// With an archive, entries are looked up inside it. Without one, entries are
    /// resolved relative to <paramref name="path"/> (or the current directory when
    /// <paramref name="path"/> is null — the command-line installer's layout).
    /// </remarks>
    public static IPackageSource From(string? path, ZipArchive? archive = null)
        => new PackageSourceImpl(path, archive);
}

/// <summary>Default <see cref="IPackageSource"/>: archive entries or loose files.</summary>
internal sealed class PackageSourceImpl : IPackageSource
{
    private readonly string? _path;
    private readonly ZipArchive? _archive;

    public PackageSourceImpl(string? path, ZipArchive? archive)
    {
        _path = path;
        _archive = archive;
    }

    public bool IsAvailable => !string.IsNullOrEmpty(_path);

    public bool Exists(string relativePath)
    {
        if (_archive is not null)
        {
            return _archive.GetEntryByName(relativePath) is not null;
        }

        return File.Exists(ResolvePath(relativePath));
    }

    public Stream OpenRead(string relativePath)
    {
        if (_archive is not null)
        {
            return _archive.OpenEntryByName(relativePath);
        }

        return File.OpenRead(ResolvePath(relativePath));
    }

    public string? ReadAllText(string relativePath)
    {
        if (!Exists(relativePath))
        {
            return null;
        }

        using Stream stream = OpenRead(relativePath);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    /// <summary>Finds a raw entry (no copy) by name, or null.</summary>
    public ZipArchiveEntry? FindEntry(string relativePath)
        => _archive?.GetEntryByName(relativePath);

    public IReadOnlyList<ZipArchiveEntry>? Entries => _archive?.Entries;

    public ZipArchive OpenZip(string relativePath)
    {
        Stream stream = OpenRead(relativePath);

        try
        {
            return new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: false);
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    private string ResolvePath(string relativePath)
        => string.IsNullOrEmpty(_path) ? relativePath : Path.Combine(_path, relativePath);
}
