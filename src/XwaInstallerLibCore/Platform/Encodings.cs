using System.Text;

namespace XwaInstallerLibCore.Platform;

/// <summary>
/// Shared encodings for the legacy XWA data files.
/// </summary>
/// <remarks>
/// These replace the private <c>_encoding</c> + <c>GetEncoding</c> boilerplate that
/// used to be copied into eight classes. Each call site previously had to remember
/// to call <see cref="EncodingSetup.EnsureRegistered"/> itself; doing it here means
/// a code-page lookup can never run before the provider is registered.
/// </remarks>
public static class Encodings
{
    /// <summary>Windows-1252, used for the text files edited by the installer.</summary>
    public static Encoding Windows1252 { get; } = Get(1252);

    /// <summary>ISO-8859-1, used for the JSON/config files.</summary>
    public static Encoding Latin1 { get; } = Get("iso-8859-1");

    private static Encoding Get(int codePage)
    {
        EncodingSetup.EnsureRegistered();
        return Encoding.GetEncoding(codePage);
    }

    private static Encoding Get(string name)
    {
        EncodingSetup.EnsureRegistered();
        return Encoding.GetEncoding(name);
    }
}
