using System.Globalization;

using PkmHub.Core.Capture;

namespace PkmHub.Tests.Capture;

public class CatchCalculatorTests
{
    [Fact]
    public void Le_catalogue_porte_les_649_pokemon_dans_l_ordre_du_pokedex()
    {
        var all = CatchSpeciesCatalog.All;

        Assert.Equal(649, all.Count);
        Assert.Equal(Enumerable.Range(1, 649), all.Select(s => s.Number));
        Assert.All(all, s => Assert.InRange(s.CatchRate, 3, 255));
    }

    [Fact]
    public void Les_noms_suivent_la_langue()
    {
        var magikarp = CatchSpeciesCatalog.All[128];

        Assert.Equal("Magicarpe", magikarp.NameIn(CultureInfo.GetCultureInfo("fr-FR")));
        Assert.Equal("Magikarp", magikarp.NameIn(CultureInfo.GetCultureInfo("en-US")));
        Assert.Equal(255, magikarp.CatchRate);
        Assert.True(magikarp.NetTarget);
    }

    [Fact]
    public void Un_taux_de_255_a_pv_bas_est_certain_avec_une_super_ball_pas_avec_une_poke_ball()
    {
        // At 1 % HP, X = 2.98 / 3 × 255 = 253.3: just short of 255 with a
        // Poké Ball, past it with the Great Ball's 1.5.
        var situation = new CatchSituation(255, 0.01, CatchStatus.None);

        Assert.True(CatchCalculator.Chance(CatchBall.Poke, situation) < 1);
        Assert.Equal(1, CatchCalculator.Chance(CatchBall.Great, situation));
    }

    [Fact]
    public void A_pv_pleins_quatre_secousses_donnent_x_sur_255()
    {
        // Rate 45, full HP, Poké Ball: X = 45 / 3 = 15. Four shake checks of
        // 65536 / √√(255 / 15) out of 65536 each: (15 / 255), about 5.9 %.
        var chance = CatchCalculator.Chance(CatchBall.Poke, new CatchSituation(45, 1, CatchStatus.None));
        var y = 65536 / Math.Sqrt(Math.Sqrt(255.0 / 15));

        Assert.Equal(Math.Pow(y / 65536, 4), chance, 9);
        Assert.Equal(15.0 / 255, chance, 9);
    }

    [Fact]
    public void Le_sommeil_compte_plus_que_la_paralysie()
    {
        var asleep = CatchCalculator.Chance(CatchBall.Ultra, new CatchSituation(3, 0.01, CatchStatus.Sleep));
        var paralysed = CatchCalculator.Chance(CatchBall.Ultra, new CatchSituation(3, 0.01, CatchStatus.Paralysis));
        var healthy = CatchCalculator.Chance(CatchBall.Ultra, new CatchSituation(3, 0.01, CatchStatus.None));

        Assert.True(asleep > paralysed);
        Assert.True(paralysed > healthy);
    }

    [Theory]
    [InlineData(1, 5)]
    [InlineData(2, 1)]
    public void La_rapide_ball_ne_vaut_qu_au_premier_tour(int turn, double bonus)
        => Assert.Equal(bonus, CatchCalculator.BallBonus(CatchBall.Quick, new CatchSituation(45, 1, CatchStatus.None, Turn: turn)));

    [Theory]
    [InlineData(1, 1)]
    [InlineData(5, 2.2)]
    [InlineData(11, 4)]
    [InlineData(30, 4)]
    public void La_chrono_ball_monte_de_0_3_par_tour_jusqu_a_4(int turn, double bonus)
        => Assert.Equal(bonus, CatchCalculator.BallBonus(CatchBall.Timer, new CatchSituation(45, 1, CatchStatus.None, Turn: turn)), 6);

    [Theory]
    [InlineData(1, 4)]
    [InlineData(16, 4)]
    [InlineData(21, 3)]
    [InlineData(31, 1)]
    [InlineData(70, 1)]
    public void La_faiblo_ball_vaut_mieux_sur_les_bas_niveaux(int level, double bonus)
        => Assert.Equal(bonus, CatchCalculator.BallBonus(CatchBall.Nest, new CatchSituation(45, 1, CatchStatus.None, Level: level)), 6);

    [Fact]
    public void Les_balls_a_condition_ne_comptent_que_quand_elle_est_remplie()
    {
        var plain = new CatchSituation(45, 1, CatchStatus.None);
        var met = plain with { NetTarget = true, NightOrCave = true, OnWater = true, Fishing = true };

        Assert.Equal(1, CatchCalculator.BallBonus(CatchBall.Net, plain));
        Assert.Equal(3.5, CatchCalculator.BallBonus(CatchBall.Net, met));
        Assert.Equal(2.5, CatchCalculator.BallBonus(CatchBall.Dusk, met));
        Assert.Equal(3.5, CatchCalculator.BallBonus(CatchBall.Dive, met));
        Assert.Equal(4, CatchCalculator.BallBonus(CatchBall.Lure, met));
    }

    [Theory]
    [InlineData(0.5, 4)]
    [InlineData(0.95, null)]
    [InlineData(0, null)]
    public void Le_nombre_de_lancers_pour_90_pourcent(double chance, int? throws)
        => Assert.Equal(throws, CatchCalculator.ThrowsFor(chance));
}
