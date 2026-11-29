using PkmHub.Core.Sessions;

namespace PkmHub.Tests.Sessions;

public class OneGamePerDeviceTests
{
    private static readonly GameOnDevice MainProfile = new("tablette1", "tablette1|0|com.pokemmo");
    private static readonly GameOnDevice SecureFolder = new("tablette1", "tablette1|150|com.pokemmo");
    private static readonly GameOnDevice OtherTablet = new("tablette2", "tablette2|0|com.pokemmo");

    [Fact]
    public void Un_deuxieme_compte_sur_la_meme_tablette_est_refuse()
        => Assert.True(OneGamePerDevice.IsBlocked(SecureFolder, [MainProfile]));

    [Fact]
    public void Un_compte_sur_une_autre_tablette_passe()
        => Assert.False(OneGamePerDevice.IsBlocked(OtherTablet, [MainProfile]));

    [Fact]
    public void Le_meme_compte_rouvert_passe()
        => Assert.False(OneGamePerDevice.IsBlocked(MainProfile, [MainProfile]));

    [Fact]
    public void Rien_ne_tourne_tout_passe()
        => Assert.False(OneGamePerDevice.IsBlocked(SecureFolder, []));
}
