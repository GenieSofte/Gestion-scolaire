using Xunit;

namespace GenieSoft.Client.Data.Tests;

/// <summary>Travail 10e : un envoi est plafonné en nombre ET en taille, pour ne jamais dépasser la limite de corps du serveur.</summary>
public sealed class MoteurSynchronisationLotsTests
{
    [Fact]
    public void Les_lots_respectent_le_nombre_et_la_taille_et_gardent_l_ordre()
    {
        int[] tailles = [3, 3, 3, 9, 1, 1, 1, 1];

        var lots = MoteurSynchronisation.DecouperEnLots(tailles, maxNombre: 3, maxTaille: 7, t => t).ToList();

        // 3+3 (un 3e dépasserait 7) | 3 | 9 seul (plus gros que la limite : son propre lot) | 1,1,1 (nombre) | 1
        Assert.Equal([[3, 3], [3], [9], [1, 1, 1], [1]], lots);
        Assert.Equal(tailles, lots.SelectMany(l => l));
    }

    [Fact]
    public void Une_liste_vide_ne_donne_aucun_lot() =>
        Assert.Empty(MoteurSynchronisation.DecouperEnLots(Array.Empty<int>(), 500, 10, t => t));
}
