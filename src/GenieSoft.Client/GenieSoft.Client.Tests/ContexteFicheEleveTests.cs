using System;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// ContexteFicheEleve.Prochain doit être lu UNE SEULE FOIS par
/// ElevesFicheViewModel puis effacé, pour qu'une construction ultérieure
/// sans nouveau contexte (ex. depuis le sélecteur de démonstration
/// MainViewModel.Ecrans) ne réutilise jamais par accident le contexte d'une
/// navigation précédente.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ContexteFicheEleveTests
{
    [AvaloniaFact]
    public void UneFicheConstruiteAvecContexteAfficheLIdentiteReelleEtEffaceLeContexte()
    {
        ContexteFicheEleve.Prochain = null;
        try
        {
            var ligne = new EleveLigne(Guid.NewGuid(), "Awa", "Kader", "M-0042", actif: false);
            ContexteFicheEleve.Prochain = ligne;

            var fiche = new ElevesFicheViewModel();

            Assert.Equal("Awa Kader", fiche.NomAffiche);
            Assert.Equal("M-0042", fiche.MatriculeAffiche);
            Assert.False(fiche.ActifAffiche);
            Assert.Equal("Inactif", fiche.StatutAffiche);
            Assert.Null(ContexteFicheEleve.Prochain);
        }
        finally
        {
            ContexteFicheEleve.Prochain = null;
        }
    }

    // RAPPORT.md §106 : l'ancienne identité de démonstration (« Aminata Souleymane », matricule figé) a été retirée.
    // Sans contexte, la fiche n'invente aucun élève : libellés neutres, aucun texte technique.
    [AvaloniaFact]
    public void UneFicheConstruiteSansContexteNInventeAucuneIdentite()
    {
        ContexteFicheEleve.Prochain = null;

        var fiche = new ElevesFicheViewModel();

        Assert.Equal("Élève", fiche.NomAffiche);
        Assert.Equal("?", fiche.InitialesAffichees);
        Assert.Equal("—", fiche.MatriculeAffiche);
        Assert.DoesNotContain("Aminata", fiche.NomAffiche);
        Assert.DoesNotContain("NE-LSA", fiche.MatriculeAffiche);
    }
}
