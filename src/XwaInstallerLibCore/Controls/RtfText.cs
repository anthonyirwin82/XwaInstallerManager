using System.Text;

namespace XwaInstallerLibCore.Controls;

/// <summary>
/// Reduces RTF to its visible text.
/// </summary>
/// <remarks>
/// Avalonia has no RTF renderer, so package license/readme RTF files are shown as
/// plain text. This is a best-effort stripper, not a full RTF parser.
/// </remarks>
public static class RtfText
{
    public static string Strip(string rtf)
    {
        var builder = new StringBuilder();
        bool escaped = false;
        bool skippingDestination = false;

        for (int i = 0; i < rtf.Length; i++)
        {
            char c = rtf[i];

            if (escaped)
            {
                escaped = false;

                switch (c)
                {
                    case '\\':
                    case '{':
                    case '}':
                        builder.Append(c);
                        break;
                    case '\'':
                        if (i + 2 < rtf.Length)
                        {
                            i += 2;
                        }
                        break;
                }

                continue;
            }

            switch (c)
            {
                case '\\':
                    escaped = true;
                    break;
                case '{':
                    skippingDestination = true;
                    break;
                case '}':
                    skippingDestination = false;
                    break;
                default:
                    if (!skippingDestination)
                    {
                        builder.Append(c);
                    }
                    break;
            }
        }

        return builder.ToString().Trim();
    }
}
