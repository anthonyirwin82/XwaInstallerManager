using System.Text;
using Xunit;
using XwaInstallerLibCore;

namespace XwaInstallerManager.Tests;

/// <summary>
/// The 2.02 check has to read the version out of a Windows program on every platform.
/// </summary>
public class ExeVersionTests : IDisposable
{
    private readonly string _root = TestPaths.CreateTempDirectory();

    public void Dispose() => TestPaths.TryDelete(_root);

    [Theory]
    [InlineData("2.02.00", true)]
    [InlineData("2.01.00", false)]
    [InlineData("2.02.001", false)]
    public void ProductVersion_DecidesTheCheck(string version, bool expected)
    {
        // Upper case, as GOG ships it.
        File.WriteAllBytes(Path.Combine(_root, "XWINGALLIANCE.EXE"), WindowsExe.Create(version));

        Assert.Equal(expected, XwaSettings.IsXWAExeVersion202(_root));
    }

    [Fact]
    public void ExeWithoutVersion_FailsTheCheck()
    {
        File.WriteAllBytes(Path.Combine(_root, "XWingAlliance.exe"), WindowsExe.Create(null));

        Assert.False(XwaSettings.IsXWAExeVersion202(_root));
    }

    [Fact]
    public void DamagedExe_FailsTheCheckWithoutThrowing()
    {
        string path = Path.Combine(_root, "XWingAlliance.exe");
        byte[] exe = WindowsExe.Create("2.02.00");

        foreach (int length in new[] { 0, 1, 64, 200, 0x200, 0x210, 0x260, 0x2A0 })
        {
            File.WriteAllBytes(path, exe[..length]);
            Assert.False(XwaSettings.IsXWAExeVersion202(_root));
        }

        // Resource offsets and lengths pointing nowhere.
        for (int i = 0x200; i < 0x2A0; i++)
        {
            byte[] damaged = (byte[])exe.Clone();
            damaged[i] = 0xFF;
            File.WriteAllBytes(path, damaged);
            _ = XwaSettings.IsXWAExeVersion202(_root);
        }
    }

    [Fact]
    public void MissingExe_FailsTheCheck()
    {
        Assert.False(XwaSettings.IsXWAExeVersion202(_root));
    }

    /// <summary>Builds the smallest 32-bit Windows program that carries a version resource.</summary>
    private static class WindowsExe
    {
        private const int HeaderSize = 0x200;
        private const int SectionRva = 0x1000;
        private const int VersionType = 16;

        public static byte[] Create(string? productVersion)
        {
            byte[] resources = productVersion is null ? Array.Empty<byte>() : CreateResources(productVersion);
            byte[] section = new byte[0x400];
            resources.CopyTo(section, 0);

            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);

            // DOS header: the magic, then the offset of the PE header at 0x3C.
            writer.Write((ushort)0x5A4D);
            writer.Write(new byte[0x3A]);
            writer.Write(0x40);

            // PE signature and COFF header: x86, one section, 224-byte optional header.
            writer.Write(0x00004550);
            writer.Write((ushort)0x014C);
            writer.Write((ushort)1);
            writer.Write(new byte[12]);
            writer.Write((ushort)224);
            writer.Write((ushort)0x0102);

            // Optional header (PE32).
            writer.Write((ushort)0x010B);
            writer.Write(new byte[26]);
            writer.Write(0x400000);             // ImageBase
            writer.Write(0x1000);               // SectionAlignment
            writer.Write(0x200);                // FileAlignment
            writer.Write((ushort)4);            // OS version
            writer.Write(new byte[6]);
            writer.Write((ushort)4);            // Subsystem version
            writer.Write(new byte[6]);
            writer.Write(0x2000);               // SizeOfImage
            writer.Write(HeaderSize);           // SizeOfHeaders
            writer.Write(0);
            writer.Write((ushort)2);            // Subsystem: GUI
            writer.Write((ushort)0);
            writer.Write(new byte[20]);
            writer.Write(16);                   // Number of data directories

            for (int directory = 0; directory < 16; directory++)
            {
                bool isResources = directory == 2 && resources.Length > 0;
                writer.Write(isResources ? SectionRva : 0);
                writer.Write(isResources ? resources.Length : 0);
            }

            // Section header.
            writer.Write(Encoding.ASCII.GetBytes(".rsrc\0\0\0"));
            writer.Write(section.Length);
            writer.Write(SectionRva);
            writer.Write(section.Length);
            writer.Write(HeaderSize);
            writer.Write(new byte[12]);
            writer.Write(0x40000040);

            writer.Write(new byte[HeaderSize - (int)stream.Position]);
            writer.Write(section);

            return stream.ToArray();
        }

        private static byte[] CreateResources(string productVersion)
        {
            byte[] version = CreateVersionInfo(productVersion);

            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);

            // Three nested directories (type, name, language) with one entry each.
            WriteDirectory(writer, VersionType, unchecked((int)0x80000018));
            WriteDirectory(writer, 1, unchecked((int)0x80000030));
            WriteDirectory(writer, 0x409, 0x48);

            writer.Write(SectionRva + 0x58);
            writer.Write(version.Length);
            writer.Write(0L);
            writer.Write(version);

            return stream.ToArray();
        }

        private static void WriteDirectory(BinaryWriter writer, int id, int offset)
        {
            writer.Write(new byte[14]);
            writer.Write((ushort)1);
            writer.Write(id);
            writer.Write(offset);
        }

        private static byte[] CreateVersionInfo(string productVersion)
        {
            byte[] product = Node("ProductVersion", 1, Encoding.Unicode.GetBytes(productVersion + "\0"), productVersion.Length + 1);
            byte[] name = Node("ProductName", 1, Encoding.Unicode.GetBytes("Test\0"), 5);
            byte[] table = Node("040904B0", 1, Array.Empty<byte>(), 0, name, product);
            byte[] strings = Node("StringFileInfo", 1, Array.Empty<byte>(), 0, table);

            // VS_FIXEDFILEINFO; Windows checks its signature.
            byte[] fixedInfo = new byte[52];
            BitConverter.GetBytes(0xFEEF04BD).CopyTo(fixedInfo, 0);
            BitConverter.GetBytes(0x00010000).CopyTo(fixedInfo, 4);

            return Node("VS_VERSION_INFO", 0, fixedInfo, fixedInfo.Length, strings);
        }

        private static byte[] Node(string key, ushort type, byte[] value, int valueLength, params byte[][] children)
        {
            var bytes = new List<byte> { 0, 0 };
            bytes.AddRange(BitConverter.GetBytes((ushort)valueLength));
            bytes.AddRange(BitConverter.GetBytes(type));
            bytes.AddRange(Encoding.Unicode.GetBytes(key + "\0"));
            Pad(bytes);
            bytes.AddRange(value);

            foreach (byte[] child in children)
            {
                Pad(bytes);
                bytes.AddRange(child);
            }

            byte[] result = bytes.ToArray();
            BitConverter.GetBytes((ushort)result.Length).CopyTo(result, 0);
            return result;
        }

        private static void Pad(List<byte> bytes)
        {
            while (bytes.Count % 4 != 0)
            {
                bytes.Add(0);
            }
        }
    }
}
