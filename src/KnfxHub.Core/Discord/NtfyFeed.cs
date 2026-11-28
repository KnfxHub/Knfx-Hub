using System.Net.Http;
using System.Text.Json;

namespace KnfxHub.Core.Discord;

/// <summary>One callout, its text made plain.</summary>
/// <param name="Ends">When it goes away, if known.</param>
/// <param name="Male">The male ratio as written ("50%"), if known.</param>
/// <param name="Eggs">The egg group as written ("Flying"), if known.</param>
public sealed record DiscordPost(ulong Id, DateTimeOffset At, string Title, string Detail, DateTimeOffset? Ends = null, string? Male = null, string? Eggs = null);

/// <summary>
/// The swarms and alphas of pokemmotools.org, read from its public ntfy
/// topics (2026-11-28): the site invites every player to subscribe to them,
/// so each Knfx-Hub reads them for itself, with no bot and no key. They
/// replaced the player's own Discord bot, which only its owner could use.
/// </summary>
public sealed class NtfyFeed : IDisposable
{
    public const string Server = "https://ntfy.pokemmotools.org/";

    public const string SwarmTopic = "swarmpings";

    public const string AlphaTopic = "alphapings";

    /// <summary>An alpha swarm lasts 75 min in the game; its ping gives no end.</summary>
    public static readonly TimeSpan AlphaLasts = TimeSpan.FromMinutes(75);

    private readonly HttpClient _http = new() { BaseAddress = new Uri(Server), Timeout = TimeSpan.FromSeconds(15) };

    public NtfyFeed() =>
        _http.DefaultRequestHeaders.UserAgent.ParseAdd($"{ProductInfo.Slug}/{ProductInfo.Version}");

    /// <summary>The server's last answer as is, kept so a callout read wrong can be looked at.</summary>
    public string LastRaw { get; private set; } = string.Empty;

    /// <summary>The pings of the last two hours on one topic, oldest first.</summary>
    /// <param name="kind">"Essaim" or "Alpha": how the ping's title is read.</param>
    public async Task<IReadOnlyList<DiscordPost>> ReadAsync(string topic, string kind, CancellationToken cancellationToken)
    {
        var body = await _http.GetStringAsync(new Uri(topic + "/json?poll=1&since=2h", UriKind.Relative), cancellationToken)
            .ConfigureAwait(false);
        LastRaw = body;

        return Parse(body, kind);
    }

    /// <summary>
    /// One JSON object per line, as ntfy answers: the title is the Pokémon
    /// ("Volcarona"), the message its region then its place ("Unova",
    /// "Relic Castle"). Written back as the callouts' usual title, so the
    /// French translation reads them as before.
    /// </summary>
    public static IReadOnlyList<DiscordPost> Parse(string body, string kind)
    {
        ArgumentNullException.ThrowIfNull(body);

        List<(DiscordPost Post, string Key)> posts = [];
        HashSet<string> deleted = new(StringComparer.Ordinal);

        foreach (var line in body.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            try
            {
                using var json = JsonDocument.Parse(line);
                var root = json.RootElement;

                // A ping the site took back (2026-11-29): ntfy says it with a
                // "message_delete" naming the ping by its sequence id.
                if (root.ValueKind == JsonValueKind.Object
                    && Text(root, "event") is "message_delete" or "message_clear")
                {
                    if ((Text(root, "sequence_id") ?? Text(root, "id")) is { } gone)
                    {
                        deleted.Add(gone);
                    }

                    continue;
                }

                if (root.ValueKind != JsonValueKind.Object
                    || Text(root, "event") is not ("message" or null)
                    || Text(root, "title") is not { Length: > 0 } pokemon
                    || !root.TryGetProperty("time", out var time)
                    || !time.TryGetInt64(out var seconds))
                {
                    continue;
                }

                var where = (Text(root, "message") ?? string.Empty)
                    .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                var region = where.Length > 1 ? where[0] : string.Empty;
                var place = where.Length > 1 ? where[1] : where.Length > 0 ? where[0] : string.Empty;
                var at = DateTimeOffset.FromUnixTimeSeconds(seconds);

                var title = kind == "Alpha"
                    ? $"Alpha {pokemon} at {place} ({region})"
                    : $"{pokemon} Swarm at {place} ({region})";

                var key = Text(root, "sequence_id") ?? Text(root, "id") ?? title;

                posts.Add((new DiscordPost(
                    Id(seconds, Text(root, "id") ?? title),
                    at,
                    title,
                    string.Empty,
                    kind == "Alpha" ? at + AlphaLasts : null), key));
            }
            catch (JsonException)
            {
                // A line that is not JSON (a keepalive cut short): the others still count.
                continue;
            }
        }

        return [.. posts.Where(p => !deleted.Contains(p.Key)).Select(p => p.Post).OrderBy(p => p.Id)];
    }

    private static string? Text(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    /// <summary>Ordered by time, the ping's own id telling apart two of the same second.</summary>
    private static ulong Id(long seconds, string id)
    {
        uint hash = 2166136261;

        foreach (var c in id)
        {
            hash = (hash ^ c) * 16777619;
        }

        return ((ulong)seconds << 20) | (hash & 0xFFFFF);
    }

    public void Dispose() => _http.Dispose();
}
