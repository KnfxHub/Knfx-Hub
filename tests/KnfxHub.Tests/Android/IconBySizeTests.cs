using KnfxHub.Core.Android;

namespace KnfxHub.Tests.Android;

public class IconBySizeTests
{
    [Fact]
    public void La_taille_d_un_png_se_lit_dans_son_entete()
    {
        var output = "res/Ab.png 89504e470d0a1a0a0000000d49484452000000c0000000c00806000000\n";

        var size = Assert.Single(IconBySize.ParseSniff(output));
        Assert.Equal(("res/Ab.png", 192, 192), size);
    }

    [Fact]
    public void L_icone_est_l_image_carree_a_une_taille_de_lanceur()
    {
        var chosen = IconBySize.Choose(
        [
            ("res/a.png", 1024, 512),
            ("res/b.png", 96, 96),
            ("res/c.png", 192, 192),
            ("res/d.png", 432, 432),
        ]);

        Assert.Equal("res/c.png", chosen);
    }

    [Fact]
    public void Sans_image_carree_rien_n_est_choisi() =>
        Assert.Null(IconBySize.Choose([("res/a.png", 300, 100)]));

    [Fact]
    public void Les_images_neuf_patch_et_minuscules_ne_sont_pas_candidates()
    {
        var names = IconBySize.Candidates(
        [
            new ApkEntry("res/a.9.png", 4000),
            new ApkEntry("res/b.png", 100),
            new ApkEntry("res/c.png", 9000),
            new ApkEntry("assets/d.png", 9000),
        ]);

        Assert.Equal("res/c.png", Assert.Single(names));
    }
}
