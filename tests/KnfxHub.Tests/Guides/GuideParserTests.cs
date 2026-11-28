using KnfxHub.Core.Guides;

namespace KnfxHub.Tests.Guides;

public class GuideParserTests
{
    [Fact]
    public void Le_run_veteran_compte_ses_vingt_neuf_arenes()
    {
        var guide = GymRerunVeteran.Load();

        Assert.Equal(["Hoenn", "Kanto", "Sinnoh", "Johto", "Unys"], guide.Regions.Select(r => r.Name));
        Assert.Equal(29, guide.Regions.SelectMany(r => r.Steps).Count(s => s.Kind == GuideStepKind.Arena));
        Assert.Equal(6, guide.Team.Count);
    }

    [Fact]
    public void Une_arene_garde_son_plan_puis_ses_si()
    {
        var first = GymRerunVeteran.Load().Regions[0].Steps[0];

        Assert.Equal("Vermilava", first.Title);
        Assert.Equal("Tortank · Togekiss", first.Lead);
        Assert.Null(first.Blocks[0].Condition);
        Assert.Equal(new GuideLine("T1", "Gicledo + Coup d’Main"), first.Blocks[0].Lines[0]);
        Assert.Equal("Si Démolosse ou Arcanin Lvl 85", first.Blocks[1].Condition);
    }

    [Fact]
    public void Les_echanges_d_objet_et_les_soins_sont_des_etapes_a_part()
    {
        var hoenn = GymRerunVeteran.Load().Regions[0].Steps;

        // A heal now comes before the first swap, as in the guide.
        Assert.Equal(GuideStepKind.Heal, hoenn[1].Kind);
        Assert.Equal(GuideStepKind.Swap, hoenn[2].Kind);
    }
}
