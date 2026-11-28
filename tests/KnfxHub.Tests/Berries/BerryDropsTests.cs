using KnfxHub.Core.Berries;

namespace KnfxHub.Tests.Berries;

/// <summary>
/// The drops gauge against what the game shows (2026-11-28): a Mepo
/// berry watered 8 h 45 earlier showed 1 drop out of 5 in the game.
/// </summary>
public sealed class BerryDropsTests
{
    private static readonly DateTimeOffset Planted = new(2026, 11, 28, 0, 0, 0, TimeSpan.Zero);

    private static Berry Mepo => BerryCatalog.All.Single(b => b.FrenchName == "Mepo");

    [Fact]
    public void Arrosee_il_y_a_8_h_45_une_Mepo_n_a_plus_que_1_ou_2_gouttes()
    {
        var watered = Planted.AddHours(9);

        var drops = BerrySchedule.DropsAt(Mepo, Planted, watered, watered.AddHours(8.75));

        Assert.InRange(drops, 1, 2);
    }

    [Fact]
    public void Les_gouttes_sont_vides_quand_le_prochain_arrosage_tombe()
    {
        var watered = Planted.AddHours(7);
        var due = BerrySchedule.NextWatering(Mepo, Planted, watered);

        Assert.Equal(5, BerrySchedule.DropsAt(Mepo, Planted, watered, watered), 3);
        Assert.Equal(0, BerrySchedule.DropsAt(Mepo, Planted, watered, due), 3);
    }

    [Fact]
    public void Une_plante_neuve_tient_jusqu_au_premier_arrosage()
    {
        var due = BerrySchedule.NextWatering(Mepo, Planted, null);

        Assert.Equal(2, BerrySchedule.DropsAt(Mepo, Planted, null, Planted), 3);
        Assert.Equal(0, BerrySchedule.DropsAt(Mepo, Planted, null, due), 3);
    }
}
