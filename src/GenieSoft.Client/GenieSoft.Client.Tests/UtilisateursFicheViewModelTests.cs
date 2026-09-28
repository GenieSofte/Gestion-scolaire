using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Utilisateurs;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre le recâblage du 2026-09-22 : l'identité affichée vient désormais de
/// ContexteFicheUtilisateur.Prochain quand la navigation arrive de
/// UtilisateursListeViewModel — même patron que ElevesFicheViewModel/
/// EnseignantsFicheViewModel/ClassesFicheViewModel/MatieresFicheViewModel.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class UtilisateursFicheViewModelTests
{
    [Fact]
    public void ConsommeLeContexteEtExposeLIdentiteReelle()
    {
        ContexteFicheUtilisateur.Prochain = null;
        try
        {
            var ligne = new UtilisateurLigne("Halima Issoufou", "halima.issoufou", true);
            ContexteFicheUtilisateur.Prochain = ligne;

            var vm = new UtilisateursFicheViewModel();

            // Le contexte doit être consommé et remis à null par le constructeur.
            Assert.Null(ContexteFicheUtilisateur.Prochain);
            Assert.Equal("Halima Issoufou", vm.NomAffiche);
            Assert.Equal("HI", vm.InitialesAffichees);
            Assert.Equal("halima.issoufou", vm.IdentifiantAffiche);
            Assert.True(vm.ActifAffiche);
            Assert.Equal("Actif", vm.StatutAffiche);
            Assert.Equal("Halima Issoufou", vm.FilAriane[1].Texte);
        }
        finally
        {
            ContexteFicheUtilisateur.Prochain = null;
        }
    }

    [Fact]
    public void RetombeSurLUtilisateurDeDemonstrationSiAucunContexte()
    {
        ContexteFicheUtilisateur.Prochain = null;

        var vm = new UtilisateursFicheViewModel();

        Assert.Equal("Amadou Souley", vm.NomAffiche);
        Assert.Equal("amadou.souley", vm.IdentifiantAffiche);
        Assert.True(vm.ActifAffiche);
    }

    [Fact]
    public void RetourDemandeLaNavigationVersLaListe()
    {
        ContexteFicheUtilisateur.Prochain = null;
        var vm = new UtilisateursFicheViewModel();
        string? ecranDemande = null;
        vm.NavigationDemandee += (_, ecran) => ecranDemande = ecran;

        vm.RetourCommand.Execute(null);

        Assert.Equal("utilisateurs", ecranDemande);
    }
}
