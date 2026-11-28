using KnfxHub.Core;

namespace KnfxHub.Tests;

public class ProductInfoTests
{
    [Fact]
    public void Slug_ne_contient_ni_espace_ni_caractere_interdit_dans_un_chemin()
    {
        Assert.False(string.IsNullOrWhiteSpace(ProductInfo.Slug));
        Assert.DoesNotContain(' ', ProductInfo.Slug);
        Assert.Empty(ProductInfo.Slug.Intersect(Path.GetInvalidFileNameChars()));
    }

    [Fact]
    public void DiscordUrl_est_une_invitation_https_que_OpenUrl_accepte()
    {
        // OpenUrl ignores anything but https: a plain http link would make
        // the button do nothing at all, without a word.
        if (ProductInfo.DiscordUrl.Length == 0)
        {
            return; // No community server yet: its buttons are gone.
        }

        var uri = new Uri(ProductInfo.DiscordUrl);

        Assert.Equal(Uri.UriSchemeHttps, uri.Scheme);
        Assert.Equal("discord.gg", uri.Host);
        Assert.Matches("^/[A-Za-z0-9]+$", uri.AbsolutePath);
    }

    [Fact]
    public void Version_est_renseignee()
    {
        Assert.Matches(@"^\d+\.\d+\.\d+", ProductInfo.Version);
    }
}

public class RepositoryAddressTests
{
    /// <summary>
    /// The repository's address is written in three places that the build
    /// cannot tie together: the code (ReleaseChannel), the file properties of
    /// the executable (Directory.Build.props) and the "security" link of the
    /// issue form. They had drifted apart, with a third address sent to
    /// Discord by the bot. Change one, and this test names the others.
    /// </summary>
    [Fact]
    public void L_adresse_du_depot_est_la_meme_partout()
    {
        var root = RepositoryRoot.Path();
        var expected = ProductInfo.RepositoryUrl;

        Assert.Contains($"<RepositoryUrl>{expected}</RepositoryUrl>", File.ReadAllText(Path.Combine(root, "Directory.Build.props")), StringComparison.Ordinal);
        Assert.Contains(expected + "/security/advisories/new", File.ReadAllText(Path.Combine(root, ".github", "ISSUE_TEMPLATE", "config.yml")), StringComparison.Ordinal);
    }
}
