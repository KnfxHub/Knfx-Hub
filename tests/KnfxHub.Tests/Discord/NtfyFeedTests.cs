using KnfxHub.Core.Discord;

namespace KnfxHub.Tests.Discord;

/// <summary>The pings of pokemmotools.org, as its ntfy server answers them (2026-11-28).</summary>
public sealed class NtfyFeedTests
{
    private const string Swarms =
        """
        {"id":"a1","time":1795900000,"event":"open","topic":"swarmpings"}
        {"id":"b2","time":1795900100,"event":"message","topic":"swarmpings","title":"Volcarona","message":"Unova\nRelic Castle"}
        {"id":"c3","time":1795900200,"event":"message","topic":"swarmpings","title":"Castform","message":"Sinnoh\nRoute 210"}
        """;

    [Fact]
    public void Un_essaim_se_lit_comme_avant()
    {
        var posts = NtfyFeed.Parse(Swarms, "Essaim");

        Assert.Equal(2, posts.Count);
        Assert.Equal("Castform Swarm at Route 210 (Sinnoh)", posts[1].Title);
        Assert.Equal("Essaim de Morphéo · Route 210 (Sinnoh)", CalloutFrench.Line(posts[1].Title));
        Assert.Null(posts[1].Ends);
    }

    [Fact]
    public void Les_annonces_vont_de_la_plus_ancienne_a_la_plus_recente()
    {
        var posts = NtfyFeed.Parse(Swarms, "Essaim");

        Assert.True(posts[0].Id < posts[1].Id);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1795900100), posts[0].At);
    }

    [Fact]
    public void Un_alpha_dure_75_minutes()
    {
        var posts = NtfyFeed.Parse(
            """{"id":"x","time":1795900000,"event":"message","title":"Murkrow","message":"Johto\nRoute 42"}""",
            "Alpha");

        var alpha = Assert.Single(posts);
        Assert.Equal("Alpha Murkrow at Route 42 (Johto)", alpha.Title);
        Assert.Equal(alpha.At + TimeSpan.FromMinutes(75), alpha.Ends);
    }

    [Fact]
    public void Un_ping_retire_par_le_site_disparait()
    {
        var posts = NtfyFeed.Parse(
            Swarms + "\n" + """{"id":"d4","time":1795900300,"event":"message_delete","sequence_id":"c3"}""",
            "Essaim");

        Assert.Equal("Volcarona Swarm at Relic Castle (Unova)", Assert.Single(posts).Title);
    }

    [Fact]
    public void Une_ligne_illisible_n_empeche_pas_les_autres()
    {
        var posts = NtfyFeed.Parse("pas du json\n" + Swarms, "Essaim");

        Assert.Equal(2, posts.Count);
    }
}
