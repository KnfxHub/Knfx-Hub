using KnfxHub.Core.Discord;

namespace KnfxHub.Tests.Discord;

public class CalloutFrenchTests
{
    [Fact]
    public void Un_essaim_passe_en_francais()
    {
        Assert.Equal("Essaim de Morphéo · Route 210 (Sinnoh)", CalloutFrench.Line("Castform Swarm at Route 210 (Sinnoh)"));
    }

    [Fact]
    public void Un_alpha_passe_en_francais()
    {
        Assert.Equal("Cornèbre Alpha · Route 42 (Johto)", CalloutFrench.Line("Alpha Murkrow at Route 42 (Johto)"));
    }

    [Fact]
    public void Unova_devient_Unys()
    {
        Assert.Equal("Essaim de Morphéo · Route 5 (Unys)", CalloutFrench.Line("Castform Swarm at Route 5 (Unova)"));
    }

    [Fact]
    public void Un_nom_en_deux_mots_et_un_lieu_connu_sont_traduits()
    {
        Assert.Equal("M. Mime · Forêt de Jade (Kanto)", CalloutFrench.Line("Mr. Mime at Viridian Forest (Kanto)"));
    }

    [Fact]
    public void Les_parties_d_une_annonce_sont_separees()
    {
        Assert.Equal(((string, string, string)?)("Cornèbre", "Route 42", "Johto"), CalloutFrench.Parts("Alpha Murkrow at Route 42 (Johto)"));
    }

    [Fact]
    public void Une_ligne_d_une_autre_forme_n_a_pas_de_parties()
    {
        Assert.Null(CalloutFrench.Parts("Bienvenue sur le serveur"));
    }
}

public class PhenoFrenchTests
{
    [Fact]
    public void Un_pheno_donne_son_type_et_son_lieu_en_francais()
    {
        Assert.Equal("Tourbillons · Autel Abondance (Unys)", CalloutFrench.Line("Water Pheno at Abundant Shrine"));
        Assert.Equal("Herbe mouvante · Route 1 (Unys)", CalloutFrench.Line("Grass Phéno at Route 1 (Unova)"));
    }

    [Fact]
    public void Les_parties_d_un_pheno_sont_separees()
    {
        Assert.Equal(((string, string, string)?)("Tourbillons", "Autel Abondance", "Unys"), CalloutFrench.Parts("Water Pheno at Abundant Shrine"));
        Assert.True(CalloutFrench.IsPheno("Water Phéno at Abundant Shrine"));
    }

    [Theory]
    [InlineData("Possibly found here: Blue-Striped Basculin", "Pokémon possible : Bargantua Motif Bleu")]
    [InlineData("Notes : (Top Center)", "Position : en haut au centre")]
    [InlineData("HMs Required : Surf", "CS : Surf")]
    [InlineData("HMs Required : Surf, Waterfall", "CS : Surf, Cascade")]
    [InlineData("⚠ SUICIDAL ⚠", "⚠ Suicidaire")]
    public void Une_ligne_utile_est_traduite(string line, string expected)
    {
        Assert.Equal(expected, CalloutFrench.Detail(line));
    }

    [Theory]
    [InlineData("You can fly there after the first visit")]
    [InlineData("   ")]
    public void Une_ligne_inutile_est_retiree(string line)
    {
        Assert.Null(CalloutFrench.Detail(line));
    }
}

public class UntranslatedPlaceTests
{
    [Theory]
    [InlineData("Water Pheno at Abundant Shrine")]
    [InlineData("Castform Swarm at Route 210 (Sinnoh)")]
    [InlineData("Alpha Murkrow at Lake of Rage (Johto)")]
    [InlineData("Bienvenue sur le serveur")]
    public void Un_lieu_connu_ou_une_route_numerotee_n_est_pas_signale(string line)
    {
        Assert.Null(CalloutFrench.UntranslatedPlace(line));
    }

    [Theory]
    [InlineData("Grass Pheno at Mystery Spot", "Mystery Spot")]
    [InlineData("Alpha Murkrow at Somewhere Unknown (Johto)", "Somewhere Unknown")]
    public void Un_lieu_sans_nom_francais_est_signale(string line, string place)
    {
        Assert.Equal(place, CalloutFrench.UntranslatedPlace(line));
    }
}
