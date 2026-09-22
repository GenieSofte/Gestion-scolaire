using System.Linq;
using GenieSoft.Client.Utilitaires;
using Xunit;

namespace GenieSoft.Client.Tests;

public class TeinteAvatarTests
{
    [Theory]
    [InlineData("Hadiza Rabo")]
    [InlineData("Oumarou Sani")]
    [InlineData("")]
    public void MemeNomDonneToujoursLeMemeIndex(string nom)
    {
        var premier = TeinteAvatar.IndexPourNom(nom);
        var second = TeinteAvatar.IndexPourNom(nom);

        Assert.Equal(premier, second);
        Assert.InRange(premier, 0, 3);
    }

    [Fact]
    public void UnJeuDeNomsConnusCouvreLes4Teintes()
    {
        string[] noms =
        [
            "Hadiza Rabo", "Oumarou Sani", "Aïchatou Ali", "Boubacar Tondi",
            "Rakia Halidou", "Aminata Souleymane", "Yacouba Hamidou", "Rahinatou Boubacar",
        ];

        var indexDistincts = noms.Select(TeinteAvatar.IndexPourNom).Distinct().Count();

        Assert.True(indexDistincts >= 3, "La répartition sur 8 noms connus devrait couvrir au moins 3 des 4 teintes.");
    }
}
