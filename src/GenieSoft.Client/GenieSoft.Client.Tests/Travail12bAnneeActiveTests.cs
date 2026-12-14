using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels.Parametres;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Travail 12b : une seule année affichée pour tout le logiciel, statut visible, ouvrir/clôturer/rouvrir.</summary>
[Collection("État applicatif statique séquentiel")]
public class Travail12bAnneeActiveTests : IDisposable
{
    private static readonly DateTime Jour = new(2026, 12, 4);
    private static readonly AnneeScolaireApiDto Passee = new(Guid.NewGuid(), "2025-2026", new(2025, 9, 1), new(2026, 7, 15), "Cloturee");
    private static readonly AnneeScolaireApiDto Courante = new(Guid.NewGuid(), "2026-2027", new(2026, 9, 1), new(2027, 7, 15), "EnCours");
    private static readonly AnneeScolaireApiDto Prochaine = new(Guid.NewGuid(), "2027-2028", new(2027, 9, 1), new(2028, 7, 15), "EnPreparation");

    public Travail12bAnneeActiveTests() => SessionUtilisateur.Fermer();
    public void Dispose() => SessionUtilisateur.Fermer();

    [Fact]
    public void Par_defaut_l_annee_en_cours_est_affichee_et_n_est_pas_en_lecture_seule()
    {
        AnneeActive.Definir([Passee, Courante, Prochaine], Jour);
        Assert.Equal(Courante, AnneeActive.Selectionnee);
        Assert.False(AnneeActive.EstLectureSeule);
        Assert.Equal("2027-2028", AnneeActive.Annees[0].Libelle);
    }

    [Fact]
    public void Choisir_une_annee_cloturee_passe_en_lecture_seule_previent_les_ecrans_et_survit_au_rechargement()
    {
        AnneeActive.Definir([Passee, Courante], Jour);
        var notifications = 0;
        void Compter() => notifications++;
        AnneeActive.Changee += Compter;
        try
        {
            AnneeActive.Choisir(Passee.Id);
            AnneeActive.Definir([Passee, Courante], Jour);
        }
        finally { AnneeActive.Changee -= Compter; }

        Assert.Equal(Passee, AnneeActive.Selectionnee);
        Assert.True(AnneeActive.EstLectureSeule);
        Assert.Equal(1, notifications);
        Assert.Equal(Passee, AnneeActive.Pour([Courante, Passee], Jour));
    }

    [Fact]
    public void A_la_deconnexion_le_choix_est_oublie_et_un_ecran_sans_cette_annee_garde_la_sienne()
    {
        AnneeActive.Definir([Passee, Courante], Jour);
        AnneeActive.Choisir(Passee.Id);
        SessionUtilisateur.Fermer();

        Assert.Null(AnneeActive.Selectionnee);
        Assert.Equal(Courante, AnneeActive.Pour([Courante], Jour));
    }

    [Theory]
    [InlineData("EnCours", "En cours")]
    [InlineData("Cloturee", "Clôturée · lecture seule")]
    [InlineData("EnPreparation", "En préparation")]
    public void Le_badge_dit_le_statut_en_clair(string statut, string attendu) =>
        Assert.Equal(attendu, AppShell.TexteStatutAnnee(statut));

    private static async Task<(AnneesScolairesViewModel Vm, FauxServiceModal Modal, List<(Guid, string, string?)> Appels)> CreerAsync(Exception? echec = null)
    {
        var annees = new FauxAnnees();
        annees.Annees.AddRange([Passee, Courante]);
        var modal = new FauxServiceModal { ReponseConfirmation = true };
        var appels = new List<(Guid, string, string?)>();
        var vm = new AnneesScolairesViewModel(annees, new FauxPeriodes(), new FauxDependants(), modal,
            (id, action, motif, _, _) => { appels.Add((id, action, motif)); return echec is null ? Task.CompletedTask : Task.FromException(echec); });
        await vm.ChargerAsync();
        return (vm, modal, appels);
    }

    [Fact]
    public async Task Refermer_demande_confirmation_appelle_le_serveur_et_affiche_un_message_de_reussite()
    {
        var (vm, modal, appels) = await CreerAsync();
        var ligne = vm.Annees.Single(l => l.Id == Courante.Id);
        Assert.True(ligne.StatutEnCours);

        await vm.CloturerAnneeCommand.ExecuteAsync(ligne);

        Assert.True(modal.Confirmations.Single().Item5); // bouton rouge : action lourde
        Assert.Equal((Courante.Id, "cloturer", (string?)null), appels.Single());
        Assert.Equal("L'année 2026-2027 est refermée : elle est de nouveau en lecture seule.", vm.MessageSucces);
    }

    [Fact]
    public async Task Rouvrir_sans_motif_suffisant_est_refuse_sans_appeler_le_serveur()
    {
        var (vm, _, appels) = await CreerAsync();
        var ligne = vm.Annees.Single(l => l.Id == Passee.Id);
        ligne.MotifReouverture = "  ok ";

        await vm.RouvrirAnneeCommand.ExecuteAsync(ligne);

        Assert.Empty(appels);
        Assert.Equal("Indiquez pourquoi vous rouvrez cette année (entre 5 et 500 caractères).", vm.MessageErreur);
    }

    [Fact]
    public async Task Rouvrir_avec_motif_envoie_le_motif_nettoye()
    {
        var (vm, _, appels) = await CreerAsync();
        var ligne = vm.Annees.Single(l => l.Id == Passee.Id);
        ligne.MotifReouverture = "  Correction d'une note oubliée ";
        ligne.MotDePasseReouverture = "secret";

        await vm.RouvrirAnneeCommand.ExecuteAsync(ligne);

        Assert.Equal((Passee.Id, "rouvrir", (string?)"Correction d'une note oubliée"), appels.Single());
        Assert.NotNull(vm.MessageSucces);
    }

    [Fact]
    public async Task Travail24_rouvrir_sans_mot_de_passe_est_refuse_sans_appeler_le_serveur()
    {
        var (vm, _, appels) = await CreerAsync();
        var ligne = vm.Annees.Single(l => l.Id == Passee.Id);
        ligne.MotifReouverture = "Correction d'une note oubliée";

        await vm.RouvrirAnneeCommand.ExecuteAsync(ligne);

        Assert.Empty(appels);
        Assert.Equal("Retapez votre mot de passe pour rouvrir cette année.", vm.MessageErreur);
    }
}
