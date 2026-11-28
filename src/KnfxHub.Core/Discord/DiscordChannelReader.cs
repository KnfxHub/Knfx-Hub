using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace KnfxHub.Core.Discord;

/// <summary>One message of a Discord channel, its text made plain.</summary>
/// <param name="Ends">When it goes away, from Alphapedia's "Despawns approximately" line, if the message has one.</param>
/// <param name="Male">The card's "Male Ratio" as written ("50%"), if it has one.</param>
/// <param name="Eggs">The card's "Egg Group" as written ("Flying"), if it has one.</param>
public sealed record DiscordPost(ulong Id, DateTimeOffset At, string Title, string Detail, DateTimeOffset? Ends = null, string? Male = null, string? Eggs = null);

/// <summary>
/// Discord asked to slow down (HTTP 429): nothing is read again before
/// <see cref="RetryAfter" /> has passed.
/// </summary>
public sealed class DiscordSlowDownException : InvalidOperationException
{
    public DiscordSlowDownException(TimeSpan retryAfter)
        : base("Discord demande de ralentir, nouvel essai dans " + Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds)) + " s.") =>
        RetryAfter = retryAfter;

    public DiscordSlowDownException()
    {
    }

    public DiscordSlowDownException(string message) : base(message)
    {
    }

    public DiscordSlowDownException(string message, Exception innerException) : base(message, innerException)
    {
    }

    public TimeSpan RetryAfter { get; }
}

/// <summary>
/// Reads the latest messages of channels on the player's own server, through
/// the player's own bot: Discord's documented way for an app to read a
/// channel (2026-11-25). Nothing is sent, only read.
/// </summary>
public sealed partial class DiscordChannelReader : IDisposable
{
    /// <summary>When Discord asks to slow down without saying for how long.</summary>
    private static readonly TimeSpan DefaultRetry = TimeSpan.FromSeconds(60);

    private readonly HttpClient _http = new() { BaseAddress = new Uri("https://discord.com/api/v10/"), Timeout = TimeSpan.FromSeconds(15) };

    public DiscordChannelReader(string token)
    {
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bot", token.Trim());
        // Discord's required form: "DiscordBot ($url, $version)".
        _http.DefaultRequestHeaders.UserAgent.ParseAdd($"DiscordBot ({ProductInfo.RepositoryUrl}, {ProductInfo.Version}) {ProductInfo.Slug}");
    }

    /// <summary>Discord's last answer as is, kept so a callout read wrong can be looked at.</summary>
    public string LastRaw { get; private set; } = string.Empty;

    /// <summary>The channel's messages after <paramref name="after" /> (or its latest ones), oldest first.</summary>
    public async Task<IReadOnlyList<DiscordPost>> ReadAsync(ulong channel, ulong? after, CancellationToken cancel)
    {
        var path = $"channels/{channel}/messages?limit=" + (after is null ? "15" : "50") + (after is { } a ? "&after=" + a : string.Empty);
        using var answer = await _http.GetAsync(path, cancel).ConfigureAwait(false);

        if (answer.StatusCode == HttpStatusCode.TooManyRequests)
        {
            throw new DiscordSlowDownException(RetryAfter(answer.Headers.RetryAfter?.Delta, answer.Headers.TryGetValues("Retry-After", out var values) ? values.FirstOrDefault() : null));
        }

        if (!answer.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(answer.StatusCode switch
            {
                HttpStatusCode.Unauthorized => "la clé du bot est refusée : recopie-la depuis le portail Discord (Reset Token).",
                HttpStatusCode.Forbidden => "le bot n'a pas accès au salon : donne-lui « Voir le salon » et « Voir les anciens messages ».",
                HttpStatusCode.NotFound => "salon introuvable : vérifie son identifiant, et que le bot est bien sur ton serveur.",
                _ => "Discord a répondu " + (int)answer.StatusCode + ".",
            });
        }

        var body = await answer.Content.ReadAsStringAsync(cancel).ConfigureAwait(false);
        LastRaw = body;
        return Parse(body);
    }

    /// <summary>
    /// How long to wait after a 429. Discord sends "Retry-After" in seconds,
    /// sometimes with decimals ("1.5"), which the typed header does not read.
    /// </summary>
    public static TimeSpan RetryAfter(TimeSpan? typed, string? raw)
    {
        if (typed is { } delta && delta > TimeSpan.Zero)
        {
            return delta;
        }

        return double.TryParse(raw, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var seconds) && seconds > 0
            ? TimeSpan.FromSeconds(Math.Min(seconds, 3600))
            : DefaultRetry;
    }

    /// <summary>A channel's messages as Discord returns them (a JSON array), made plain, oldest first.</summary>
    public static IReadOnlyList<DiscordPost> Parse(string body)
    {
        using var json = JsonDocument.Parse(body);
        List<DiscordPost> posts = [];

        if (json.RootElement.ValueKind != JsonValueKind.Array)
        {
            return posts;
        }

        foreach (var message in json.RootElement.EnumerateArray())
        {
            var id = ulong.Parse(message.GetProperty("id").GetString()!, System.Globalization.CultureInfo.InvariantCulture);
            var at = message.TryGetProperty("timestamp", out var time) && time.TryGetDateTimeOffset(out var when) ? when : DateTimeOffset.UtcNow;
            var raw = Text(message, "content");
            var content = Plain(string.Join("\n", raw.Split('\n').Where(l => DespawnAt(l) is null)));
            var endsInContent = raw.Split('\n').Select(DespawnAt).FirstOrDefault(t => t is not null);
            string title = string.Empty;
            List<string> detail = [];
            DateTimeOffset? ends = null;

            if (message.TryGetProperty("embeds", out var embeds))
            {
                foreach (var embed in embeds.EnumerateArray())
                {
                    if (title.Length == 0)
                    {
                        title = Plain(Text(embed, "title"));
                    }

                    var description = Text(embed, "description");

                    // "Despawns approximately: <t:…:R>" kept as the end time, not as a line.
                    foreach (var line in description.Split('\n'))
                    {
                        if (DespawnAt(line) is { } gone)
                        {
                            ends ??= gone;
                        }
                        else
                        {
                            AddLine(detail, Plain(line));
                        }
                    }

                    if (embed.TryGetProperty("fields", out var fields))
                    {
                        foreach (var field in fields.EnumerateArray())
                        {
                            if (DespawnAt(Text(field, "name") + " " + Text(field, "value")) is { } fieldGone)
                            {
                                ends ??= fieldGone;
                                continue;
                            }

                            var name = Plain(Text(field, "name"));
                            var value = Plain(Text(field, "value"));
                            AddLine(detail, name.Length > 0 && value.Length > 0 ? name + " : " + value : name + value);
                        }
                    }
                }
            }

            // Newer bot messages put their text in "components" (text blocks) rather than a card.
            if (message.TryGetProperty("components", out var components))
            {
                List<string> blocks = [];
                Collect(components, "content", blocks);

                foreach (var block in blocks)
                {
                    foreach (var line in block.Split('\n'))
                    {
                        if (DespawnAt(line) is { } blockGone)
                        {
                            ends ??= blockGone;
                        }
                        else if (title.Length == 0)
                        {
                            title = Plain(line);
                        }
                        else
                        {
                            AddLine(detail, Plain(line));
                        }
                    }
                }
            }

            // A card-style callout ("## Alpha Murkrow", "Region: Johto", "Location: Route 42", moves…):
            // one line, like the short ones, without the sheet below it.
            var region = detail.Select(l => FieldLine().Match(l)).FirstOrDefault(m => m.Success && m.Groups[1].Value.Equals("Region", StringComparison.OrdinalIgnoreCase));
            var place = detail.Select(l => FieldLine().Match(l)).FirstOrDefault(m => m.Success && m.Groups[1].Value.Equals("Location", StringComparison.OrdinalIgnoreCase));

            string? male = null;
            string? eggs = null;

            if (title.Length > 0 && region is not null && place is not null)
            {
                // Of the sheet, only the gender ratio and the egg group are kept.
                foreach (var line in detail)
                {
                    if (FieldLine().Match(line) is { Success: true } field)
                    {
                        if (field.Groups[1].Value.StartsWith("Male", StringComparison.OrdinalIgnoreCase) || field.Groups[1].Value.StartsWith("Gender", StringComparison.OrdinalIgnoreCase))
                        {
                            male ??= field.Groups[2].Value.Trim();
                        }
                        else if (field.Groups[1].Value.StartsWith("Egg", StringComparison.OrdinalIgnoreCase))
                        {
                            eggs ??= field.Groups[2].Value.Trim();
                        }
                    }
                }

                title = title + " at " + place.Groups[2].Value.Trim() + " (" + region.Groups[2].Value.Trim() + ")";
                detail.Clear();
            }

            // Still no end time: any "despawn" anywhere in the message, its time in the same text or just after.
            if (ends is null)
            {
                List<string> all = [];
                Collect(message, null, all);

                for (var i = 0; i < all.Count && ends is null; i++)
                {
                    if (all[i].Contains("despawn", StringComparison.OrdinalIgnoreCase))
                    {
                        for (var j = i; j < Math.Min(all.Count, i + 4) && ends is null; j++)
                        {
                            if (DiscordTime().Match(all[j]) is { Success: true } stamp)
                            {
                                ends = DateTimeOffset.FromUnixTimeSeconds(long.Parse(stamp.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture));
                            }
                        }
                    }
                }

                // The despawn line itself out of what is shown.
                detail.RemoveAll(l => l.Contains("despawn", StringComparison.OrdinalIgnoreCase));
            }

            // The message's own words first when it has them ("Lumineon Swarm at Route 17"), the card's title after.
            if (content.Length > 0)
            {
                if (title.Length > 0 && !string.Equals(title, content, StringComparison.OrdinalIgnoreCase))
                {
                    detail.Insert(0, title);
                }

                title = content;
            }

            ends ??= endsInContent;

            if (title.Length > 0 || detail.Count > 0)
            {
                posts.Add(new DiscordPost(id, at, title.Length > 0 ? title : detail[0], string.Join("\n", title.Length > 0 ? detail : detail.Skip(1)), ends, male, eggs));
            }
        }

        posts.Sort((x, y) => x.Id.CompareTo(y.Id));
        return posts;
    }

    /// <summary>The name of the Discord server a channel belongs to, or null when it cannot be read.</summary>
    public async Task<string?> ServerNameAsync(ulong channel, CancellationToken cancel)
    {
        try
        {
            using var answer = await _http.GetAsync($"channels/{channel}", cancel).ConfigureAwait(false);

            if (!answer.IsSuccessStatusCode)
            {
                return null;
            }

            using var json = JsonDocument.Parse(await answer.Content.ReadAsStringAsync(cancel).ConfigureAwait(false));
            var guild = Text(json.RootElement, "guild_id");

            if (guild.Length == 0)
            {
                return null;
            }

            using var server = await _http.GetAsync($"guilds/{guild}", cancel).ConfigureAwait(false);

            if (!server.IsSuccessStatusCode)
            {
                return null;
            }

            using var details = JsonDocument.Parse(await server.Content.ReadAsStringAsync(cancel).ConfigureAwait(false));
            var name = Text(details.RootElement, "name");
            return name.Length > 0 ? name : null;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            // Best effort: a failure here changes nothing the player could act on.
            return null;
        }
    }

    public void Dispose() => _http.Dispose();

    /// <summary>The time in a "Despawns … &lt;t:…&gt;" line, or null for any other line.</summary>
    private static DateTimeOffset? DespawnAt(string text)
    {
        if (!text.Contains("despawn", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (DiscordTime().Match(text) is not { Success: true } time)
        {
            // "Despawned" with no time: already over.
            return text.Contains("despawned", StringComparison.OrdinalIgnoreCase) ? DateTimeOffset.UtcNow : null;
        }

        return DateTimeOffset.FromUnixTimeSeconds(long.Parse(time.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>Every string under <paramref name="element" />, in order; only those named <paramref name="only" /> when given.</summary>
    private static void Collect(JsonElement element, string? only, List<string> found)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject())
                {
                    if (property.Value.ValueKind == JsonValueKind.String)
                    {
                        if (only is null || property.NameEquals(only))
                        {
                            found.Add(property.Value.GetString() ?? string.Empty);
                        }
                    }
                    else
                    {
                        Collect(property.Value, only, found);
                    }
                }

                break;
            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    Collect(item, only, found);
                }

                break;
        }
    }

    private static string Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : string.Empty;

    private static void AddLine(List<string> lines, string line)
    {
        if (line.Length > 0)
        {
            lines.Add(line);
        }
    }

    /// <summary>Discord's markup made plain: role pings and emojis out, links to their words, its timestamps to local time.</summary>
    private static string Plain(string text)
    {
        text = DiscordTime().Replace(text, m =>
        {
            var at = DateTimeOffset.FromUnixTimeSeconds(long.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)).ToLocalTime();
            return at.ToString(at.Date == DateTime.Today ? "HH:mm" : "dd/MM HH:mm", System.Globalization.CultureInfo.CurrentCulture);
        });
        text = Mention().Replace(text, string.Empty);
        text = CustomEmoji().Replace(text, string.Empty);
        text = Link().Replace(text, "$1");
        text = text.Replace("**", string.Empty, StringComparison.Ordinal).Replace("__", string.Empty, StringComparison.Ordinal)
            .Replace("`", string.Empty, StringComparison.Ordinal).Replace("~~", string.Empty, StringComparison.Ordinal);
        text = Heading().Replace(text, string.Empty);
        return Spaces().Replace(text, " ").Trim();
    }

    [GeneratedRegex(@"^\s*(?:-#|#{1,3})\s*")]
    private static partial Regex Heading();

    [GeneratedRegex(@"^\s*(Region|Location|Male Ratio|Gender Ratio|Egg Groups?)\s*:\s*(.+)$", RegexOptions.IgnoreCase)]
    private static partial Regex FieldLine();

    [GeneratedRegex(@"<t:(\d+)(?::[a-zA-Z])?>")]
    private static partial Regex DiscordTime();

    [GeneratedRegex(@"<@[!&]?\d+>|@everyone|@here")]
    private static partial Regex Mention();

    [GeneratedRegex(@"<a?:\w+:\d+>")]
    private static partial Regex CustomEmoji();

    [GeneratedRegex(@"\[([^\]]+)\]\((?:https?://[^)]+)\)")]
    private static partial Regex Link();

    [GeneratedRegex(@"[ \t]{2,}")]
    private static partial Regex Spaces();
}
