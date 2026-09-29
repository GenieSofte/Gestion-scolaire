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

    [AvaloniaFact]
    public void UneFicheConstruiteSansContexteGardeLaDemonstrationParDefaut()
    {
        ContexteFicheEleve.Prochain = null;

        var fiche = new ElevesFicheViewModel();

        Assert.Equal("Aminata Souleymane", fiche.NomAffiche);
        Assert.Equal("NE-LSA-2026-0107", fiche.MatriculeAffiche);
        Assert.True(fiche.ActifAffiche);
        Assert.Equal("Actif", fiche.StatutAffiche);
    }
}
