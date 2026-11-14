using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels;
using GenieSoft.Client.ViewModels.EmploiDuTemps;
using GenieSoft.Client.Views.EmploiDuTemps;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Tests.ViewModels;

/// <summary>Régression : un compte Enseignant qui cliquait « Emploi du temps » dans le menu restait sur place (la fiche de l'enseignant
/// connecté était demandée à un service jamais enregistré, l'exception avalée abandonnait la navigation).</summary>
[Collection("État applicatif statique séquentiel")]
public class NavigationEmploiDuTempsEnseignantTests : IDisposable
{
    public void Dispose() => SessionUtilisateur.Fermer();

    [AvaloniaFact]
    public async Task Le_menu_Emploi_du_temps_ouvre_celui_de_l_enseignant_connecte()
    {
        var utilisateurId = Guid.NewGuid();
        Guid enseignantId;
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            var etablissement = new Etablissement(Guid.NewGuid(), "École EDT enseignant", Secteur.Prive);
            contexte.Etablissements.Add(etablissement);
            var statut = new StatutEnseignant($"P{Guid.NewGuid():N}"[..10], "Permanent", false, etablissement.Id);
            contexte.StatutsEnseignants.Add(statut);
            var moi = new Enseignant(etablissement.Id, "Zeinabou", "Moussa", statut.Id, "ENS-0042");
            moi.LierCompte(utilisateurId, DateTime.UtcNow);
            contexte.Enseignants.AddRange(moi, new Enseignant(etablissement.Id, "Ibrahim", "Garba", statut.Id, "ENS-0043"));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
            enseignantId = moi.Id;
            ConfigurationClient.DefinirPourLesTests(new ConfigurationClient { ApiBaseUrl = "http://localhost", EtablissementId = etablissement.Id });
        }

        SessionUtilisateur.Ouvrir("jeton", utilisateurId, "Zeinabou Moussa", [CodesPermission.CreneauEdtConsulter], estEnseignant: true);

        var principal = new MainViewModel();
        principal.EcranSelectionne = principal.Ecrans.Single(e => e.Nom == "Classes");
        var shell = Assert.IsType<AppShell>(principal.EcranActuel);

        shell.NaviguerCommand.Execute("emploi-du-temps");

        for (var i = 0; i < 200 && (principal.EcranActuel as AppShell)?.Content is not EmploiDuTempsView; i++)
        {
            await Task.Delay(25, TestContext.Current.CancellationToken);
            Dispatcher.UIThread.RunJobs();
        }

        var vue = Assert.IsType<EmploiDuTempsView>(Assert.IsType<AppShell>(principal.EcranActuel).Content);
        var vm = Assert.IsType<EmploiDuTempsViewModel>(vue.DataContext);
        Assert.False(vm.ModeClasse);
        for (var i = 0; i < 200 && vm.SujetSelectionne is null; i++)
        {
            await Task.Delay(25, TestContext.Current.CancellationToken);
            Dispatcher.UIThread.RunJobs();
        }

        Assert.Equal(enseignantId, vm.SujetSelectionne?.Id);

        // Régression : l'enseignant ne voit que son propre emploi du temps (ni les autres enseignants, ni le mode Classe), en lecture seule.
        Assert.Equal(enseignantId, Assert.Single(vm.Sujets).Id);
        Assert.False(vm.BasculerModeClasseCommand.CanExecute(null));
        vm.BasculerModeClasseCommand.Execute(null);
        Assert.False(vm.ModeClasse);
        Assert.Equal(enseignantId, vm.SujetSelectionne?.Id);
        Assert.False(vm.PeutCreerCreneau);
        Assert.False(vm.PeutModifierCreneau);
    }
}
