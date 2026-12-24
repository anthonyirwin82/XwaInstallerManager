using System.Buffers.Binary;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text;

namespace XwaInstallerLibCore.IO;

/// <summary>
/// Reads the product version stored in a Windows program.
/// </summary>
/// <remarks>
/// <see cref="System.Diagnostics.FileVersionInfo"/> reads version resources only on
/// Windows. On Linux and macOS it understands .NET assemblies and reports no version
/// for a native program such as <c>XWingAlliance.exe</c>.
/// </remarks>
public static class ExeVersion
{
    private const uint VersionResourceType = 16;
    private const uint SubdirectoryFlag = 0x80000000;

    /// <summary>
    /// Returns the ProductVersion string, or null when the program does not have one.
    /// </summary>
    /// <exception cref="BadImageFormatException">The file is not a valid Windows program.</exception>
    public static string? ReadProductVersion(string path)
    {
        using var reader = new PEReader(File.OpenRead(path));

        if (reader.PEHeaders.PEHeader is not { } header || header.ResourceTableDirectory.Size == 0)
        {
            return null;
        }

        byte[] resources = reader.GetSectionData(header.ResourceTableDirectory.RelativeVirtualAddress).GetContent().ToArray();

        // The tree is type, then name, then language. A program has one version
        // resource, so take the first name and language.
        if (FindEntry(resources, 0, VersionResourceType) is not { } names
            || FindEntry(resources, names) is not { } languages
            || FindEntry(resources, languages) is not { } dataEntry)
        {
            return null;
        }

        int dataRva = (int)ReadUInt32(resources, dataEntry);
        int dataSize = (int)ReadUInt32(resources, dataEntry + 4);
        PEMemoryBlock block = reader.GetSectionData(dataRva);

        if (dataSize < 0 || dataSize > block.Length)
        {
            throw new BadImageFormatException("The version resource is truncated.");
        }

        return FindString(block.GetContent(0, dataSize).ToArray(), "ProductVersion");
    }

    /// <summary>
    /// Finds an entry of a resource directory by id, or the first one when
    /// <paramref name="id"/> is null, and returns the offset it points to.
    /// </summary>
    private static int? FindEntry(byte[] resources, int directory, uint? id = null)
    {
        int count = ReadUInt16(resources, directory + 12) + ReadUInt16(resources, directory + 14);

        for (int i = 0; i < count; i++)
        {
            int entry = directory + 16 + (i * 8);

            if (id is null || ReadUInt32(resources, entry) == id)
            {
                return (int)(ReadUInt32(resources, entry + 4) & ~SubdirectoryFlag);
            }
        }

        return null;
    }

    /// <summary>
    /// Finds a named string in a VS_VERSIONINFO block: root, StringFileInfo, one
    /// StringTable per language, then the strings themselves.
    /// </summary>
    private static string? FindString(byte[] data, string name)
    {
        foreach (Node info in Children(data, ReadNode(data, 0)))
        {
            if (info.Key != "StringFileInfo")
            {
                continue;
            }

            foreach (Node table in Children(data, info))
            {
                foreach (Node entry in Children(data, table))
                {
                    if (entry.Key == name)
                    {
                        return ReadText(data, entry.ValueStart, entry.End);
                    }
                }
            }
        }

        return null;
    }

    private static IEnumerable<Node> Children(byte[] data, Node parent)
    {
        int offset = Align(parent.ValueStart + parent.ValueSize);

        while (offset < parent.End)
        {
            Node child = ReadNode(data, offset);
            yield return child;
            offset = Align(child.End);
        }
    }

    private static Node ReadNode(byte[] data, int offset)
    {
        const int HeaderSize = 6;

        int length = ReadUInt16(data, offset);
        int valueLength = ReadUInt16(data, offset + 2);
        bool isText = ReadUInt16(data, offset + 4) == 1;
        int end = offset + length;

        // A length shorter than the header would never move on to the next node.
        if (length < HeaderSize || end > data.Length)
        {
            throw new BadImageFormatException("The version resource is damaged.");
        }

        string key = ReadText(data, offset + HeaderSize, end);
        int valueStart = Align(offset + HeaderSize + ((key.Length + 1) * 2));

        // Text lengths count characters, not bytes.
        return new Node(key, valueStart, isText ? valueLength * 2 : valueLength, end);
    }

    /// <summary>Reads UTF-16 text up to its terminator or <paramref name="end"/>.</summary>
    private static string ReadText(byte[] data, int start, int end)
    {
        var text = new StringBuilder();

        for (int i = start; i + 1 < end; i += 2)
        {
            char c = (char)ReadUInt16(data, i);

            if (c == '\0')
            {
                break;
            }

            text.Append(c);
        }

        return text.ToString();
    }

    private static int Align(int offset) => (offset + 3) & ~3;

    private static ushort ReadUInt16(byte[] data, int offset)
        => BinaryPrimitives.ReadUInt16LittleEndian(Slice(data, offset, 2));

    private static uint ReadUInt32(byte[] data, int offset)
        => BinaryPrimitives.ReadUInt32LittleEndian(Slice(data, offset, 4));

    private static ReadOnlySpan<byte> Slice(byte[] data, int offset, int length)
        => offset >= 0 && offset <= data.Length - length
            ? data.AsSpan(offset, length)
            : throw new BadImageFormatException("The resource data is truncated.");

    /// <summary>One block of a VS_VERSIONINFO tree.</summary>
    private readonly record struct Node(string Key, int ValueStart, int ValueSize, int End);
}
