using System.Globalization;

namespace KnfxHub.Core.Android;

/// <summary>
/// Finding the launcher icon by its shape when its name is gone.
///
/// **Why.** An archive built with shortened resource paths keeps its
/// images flat, "res/Ab.png", without folder or name: PokeMMO's had no
/// entry under res/mipmap at all (2026-11-24). What stays is the image
/// itself: a launcher icon is square and comes in the template's sizes,
/// 48 to 192 pixels. Its first bytes give its size, so only a few dozen
/// bytes per image cross the cable.
/// </summary>
public static class IconBySize
{
    /// <summary>Sizes Android's template draws a launcher icon at, mdpi to xxxhdpi.</summary>
    private static readonly int[] LauncherSizes = [192, 144, 96, 72, 48];

    /// <summary>The images worth sniffing among a flat listing, most likely first.</summary>
    public static IReadOnlyList<string> Candidates(IEnumerable<ApkEntry> entries, int limit = 120) =>
        [.. entries
            .Where(e => e.Length >= 512 && e.Length <= LauncherIconChoice.MaximumBytes
                && e.Name.StartsWith("res/", StringComparison.OrdinalIgnoreCase)
                && (e.Name.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                    || e.Name.EndsWith(".webp", StringComparison.OrdinalIgnoreCase))
                && !e.Name.Contains(".9.", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(e => e.Length)
            .Take(limit)
            .Select(e => e.Name)];

    /// <summary>
    /// The shell loop that prints, for each image, its name then its first
    /// 32 bytes in hexadecimal: one call for all of them.
    /// </summary>
    public static string SniffCommand(string apk, IEnumerable<string> names) =>
        "for f in " + string.Join(' ', names.Select(AndroidShell.Quote))
        + "; do printf '%s ' \"$f\"; unzip -p " + AndroidShell.Quote(apk)
        + " \"$f\" 2>/dev/null | head -c 32 | od -An -tx1 | tr -d ' \\n'; echo; done";

    /// <summary>Reads the loop's answer into each image's size.</summary>
    public static IReadOnlyList<(string Name, int Width, int Height)> ParseSniff(string? output)
    {
        List<(string, int, int)> sizes = [];

        if (string.IsNullOrWhiteSpace(output))
        {
            return sizes;
        }

        foreach (var raw in output.Split('\n'))
        {
            var line = raw.Trim();
            var space = line.LastIndexOf(' ');

            if (space <= 0)
            {
                continue;
            }

            var hex = line[(space + 1)..];
            var bytes = new List<byte>();

            for (var i = 0; i + 1 < hex.Length; i += 2)
            {
                if (byte.TryParse(hex.AsSpan(i, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var b))
                {
                    bytes.Add(b);
                }
            }

            if (SizeOf([.. bytes]) is { } size)
            {
                sizes.Add((line[..space], size.Width, size.Height));
            }
        }

        return sizes;
    }

    /// <summary>An image's size from its first bytes, PNG or WebP, or null.</summary>
    public static (int Width, int Height)? SizeOf(byte[] head)
    {
        ArgumentNullException.ThrowIfNull(head);

        if (head.Length >= 24 && head[0] == 0x89 && head[1] == 0x50 && head[2] == 0x4E && head[3] == 0x47)
        {
            return (BigEndian(head, 16), BigEndian(head, 20));
        }

        if (head.Length >= 30 && head[0] == 'R' && head[1] == 'I' && head[2] == 'F' && head[3] == 'F'
            && head[8] == 'W' && head[9] == 'E' && head[10] == 'B' && head[11] == 'P')
        {
            var chunk = System.Text.Encoding.ASCII.GetString(head, 12, 4);

            return chunk switch
            {
                "VP8X" => (1 + (head[24] | (head[25] << 8) | (head[26] << 16)), 1 + (head[27] | (head[28] << 8) | (head[29] << 16))),
                "VP8 " => ((head[26] | (head[27] << 8)) & 0x3FFF, (head[28] | (head[29] << 8)) & 0x3FFF),
                "VP8L" when head[20] == 0x2F => (
                    1 + ((head[21] | (head[22] << 8)) & 0x3FFF),
                    1 + (((head[22] >> 6) | (head[23] << 2) | (head[24] << 10)) & 0x3FFF)),
                _ => null,
            };
        }

        return null;
    }

    /// <summary>
    /// The launcher icon among sized images: square, at one of the
    /// template's sizes, the largest; else the largest square up to 512.
    /// </summary>
    public static string? Choose(IEnumerable<(string Name, int Width, int Height)> images) =>
        images
            .Where(i => i.Width >= 48 && i.Width <= 512 && Math.Abs(i.Width - i.Height) <= 2)
            .OrderBy(i => Array.IndexOf(LauncherSizes, i.Width) >= 0 ? 0 : 1)
            .ThenByDescending(i => i.Width)
            .ThenBy(i => i.Name, StringComparer.Ordinal)
            .Select(i => i.Name)
            .FirstOrDefault();

    private static int BigEndian(byte[] bytes, int at) =>
        (bytes[at] << 24) | (bytes[at + 1] << 16) | (bytes[at + 2] << 8) | bytes[at + 3];
}
