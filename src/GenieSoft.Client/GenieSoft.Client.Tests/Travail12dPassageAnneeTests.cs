using System;
using System.Linq;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels.Parametres;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Travail 12d : « Préparer l'année suivante » dans Paramètres › Années.</summary>
[Collection("État applicatif statique séquentiel")]
public class Travail12dPassageAnneeTests : IDisposable
{
    private static readonly AnneeScolaireApiDto Courante = new(Guid.NewGuid(), "2026-2027", new(2026, 9, 1), new(2027, 7, 15), "EnCours");

    public Travail12dPassageAnneeTests() => SessionUtilisateur.Fermer();
    public void Dispose() => SessionUtilisateur.Fermer();

    [Theory]
    [InlineData("2026-2027", "2027-2028")]
    [InlineData(" 2026 / 2027 ", "2027-2028")]
    [InlineData("Année A", "Année A (suivante)")]
    public void Le_libelle_suivant_est_propose(string libelle, string attendu) =>
        Assert.Equal(attendu, AnneesScolairesViewModel.LibelleSuivant(libelle));

    [Fact]
    public async Task Preparer_propose_l_annee_suivante_un_an_plus_tard_et_annonce_le_bilan()
    {
        var annees = new FauxAnnees();
        annees.Annees.Add(Courante);
        var modal = new FauxServiceModal { ReponseConfirmation = true };
        (Guid Source, string Libelle, DateTime Debut, DateTime Fin)? appel = null;
        var vm = new AnneesScolairesViewModel(annees, new FauxPeriodes(), new FauxDependants(), modal,
            preparerSuivante: (id, libelle, debut, fin, _) =>
            {
                appel = (id, libelle, debut, fin);
                return Task.FromResult(new BilanPassageAnnee(Guid.NewGuid(), libelle, 12, 3));
            });
        await vm.ChargerAsync();

        await vm.PreparerAnneeSuivanteCommand.ExecuteAsync(vm.Annees.Single());

        Assert.Equal((Courante.Id, "2027-2028", new DateTime(2027, 9, 1), new DateTime(2028, 7, 15)), appel);
        Assert.Equal("L'année 2027-2028 est prête : 12 classe(s) et 3 période(s) créées. Ouvrez-la quand vous voulez la mettre en service.", vm.MessageSucces);
    }

    [Fact]
    public async Task Un_echec_affiche_un_message_clair_sans_detail_technique()
    {
        var annees = new FauxAnnees();
        annees.Annees.Add(Courante);
        var modal = new FauxServiceModal { ReponseConfirmation = true, Echec = new InvalidOperationException("SQLite Error 19") };
        var vm = new AnneesScolairesViewModel(annees, new FauxPeriodes(), new FauxDependants(), modal,
            preparerSuivante: (_, _, _, _, _) => Task.FromResult(new BilanPassageAnnee(Guid.NewGuid(), "x", 0, 0)));
        await vm.ChargerAsync();

        await vm.PreparerAnneeSuivanteCommand.ExecuteAsync(vm.Annees.Single());

        Assert.DoesNotContain("SQLite", vm.MessageErreur);
        Assert.NotNull(vm.MessageErreur);
    }
}
