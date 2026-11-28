using KnfxHub.Core.Discord;

namespace KnfxHub.Tests.Discord;

/// <summary>
/// Alphapedia's messages as Discord returns them. When a callout is read
/// wrong, the app keeps Discord's last answer in
/// %LOCALAPPDATA%\KnfxHub\event-*.json: one of its messages is the case to add here.
/// </summary>
public class DiscordChannelReaderTests
{
    [Fact]
    public void Une_annonce_courte_donne_son_texte_comme_titre()
    {
        var posts = DiscordChannelReader.Parse("""
            [{ "id": "1001", "timestamp": "2026-11-25T20:00:00.000000+00:00", "content": "Lumineon Swarm at Route 17 (Kanto)" }]
            """);

        var post = Assert.Single(posts);
        Assert.Equal(1001UL, post.Id);
        Assert.Equal("Lumineon Swarm at Route 17 (Kanto)", post.Title);
        Assert.Empty(post.Detail);
        Assert.Null(post.Ends);
        Assert.Equal(new DateTimeOffset(2026, 11, 25, 20, 0, 0, TimeSpan.Zero), post.At);
    }

    [Fact]
    public void Une_carte_garde_le_lieu_la_fin_le_ratio_et_le_groupe_d_oeuf()
    {
        var posts = DiscordChannelReader.Parse("""
            [{
              "id": "2002",
              "timestamp": "2026-11-25T20:00:00.000000+00:00",
              "content": "",
              "embeds": [{
                "title": "## Alpha Murkrow",
                "description": "Region: Johto\nLocation: Route 42\nMale Ratio: 50%\nEgg Group: Flying\nDespawns approximately: <t:1764100000:R>"
              }]
            }]
            """);

        var post = Assert.Single(posts);
        Assert.Equal("Alpha Murkrow at Route 42 (Johto)", post.Title);
        Assert.Empty(post.Detail);
        Assert.Equal((DateTimeOffset?)DateTimeOffset.FromUnixTimeSeconds(1764100000), post.Ends);
        Assert.Equal("50%", post.Male);
        Assert.Equal("Flying", post.Eggs);
    }

    [Fact]
    public void Les_mentions_de_role_sont_retirees()
    {
        var post = Assert.Single(DiscordChannelReader.Parse("""
            [{ "id": "3003", "content": "<@&123456> Pidgey Swarm at Route 1 (Kanto)" }]
            """));

        Assert.Equal("Pidgey Swarm at Route 1 (Kanto)", post.Title);
    }

    [Fact]
    public void Une_annonce_marquee_despawned_est_deja_finie()
    {
        var post = Assert.Single(DiscordChannelReader.Parse("""
            [{ "id": "4004", "content": "Ralts Swarm at Route 102 (Hoenn)\nDespawned" }]
            """));

        Assert.Equal("Ralts Swarm at Route 102 (Hoenn)", post.Title);
        Assert.True(post.Ends is { } ends && ends <= DateTimeOffset.UtcNow);
    }

    [Fact]
    public void Les_messages_sont_rendus_du_plus_ancien_au_plus_recent()
    {
        var posts = DiscordChannelReader.Parse("""
            [
              { "id": "20", "content": "Castform Swarm at Route 210 (Sinnoh)" },
              { "id": "10", "content": "Pidgey Swarm at Route 1 (Kanto)" }
            ]
            """);

        Assert.Equal([10UL, 20UL], posts.Select(p => p.Id));
    }

    [Fact]
    public void Un_message_vide_est_ignore()
    {
        Assert.Empty(DiscordChannelReader.Parse("""[{ "id": "5005", "content": "" }]"""));
    }

    [Fact]
    public void Une_reponse_qui_n_est_pas_une_liste_ne_donne_rien()
    {
        Assert.Empty(DiscordChannelReader.Parse("""{ "message": "Unknown Channel", "code": 10003 }"""));
    }

    [Theory]
    [InlineData(null, "1.5", 1.5)]
    [InlineData(3.0, null, 3.0)]
    [InlineData(null, null, 60.0)]
    [InlineData(null, "pas un nombre", 60.0)]
    [InlineData(null, "99999", 3600.0)]
    public void Le_delai_demande_par_Discord_est_respecte(double? typedSeconds, string? raw, double expectedSeconds)
    {
        var typed = typedSeconds is { } seconds ? TimeSpan.FromSeconds(seconds) : (TimeSpan?)null;

        Assert.Equal(TimeSpan.FromSeconds(expectedSeconds), DiscordChannelReader.RetryAfter(typed, raw));
    }
}
