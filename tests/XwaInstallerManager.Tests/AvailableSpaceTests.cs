using Xunit;
using XwaInstallerLibCore;

namespace XwaInstallerManager.Tests;

/// <summary>
/// Free space must be measured on the file system that holds the folder.
/// </summary>
public class AvailableSpaceTests
{
    [Fact]
    public void MountedFileSystem_IsMeasuredInsteadOfTheRoot()
    {
        // /proc is always a separate file system with no free space, so any other
        // answer means "/" was measured.
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        Assert.Equal(0L, IOHelpers.GetDirectoryAvailableSpace("/proc"));
    }

    [Fact]
    public void OrdinaryFolder_HasFreeSpace()
    {
        string root = TestPaths.CreateTempDirectory();

        try
        {
            Assert.True(IOHelpers.GetDirectoryAvailableSpace(root) > 0);
        }
        finally
        {
            TestPaths.TryDelete(root);
        }
    }

    [Fact]
    public void MissingFolder_HasNoFreeSpace()
    {
        Assert.Equal(0L, IOHelpers.GetDirectoryAvailableSpace(Path.Combine(Path.GetTempPath(), "xwa-does-not-exist")));
    }
}
