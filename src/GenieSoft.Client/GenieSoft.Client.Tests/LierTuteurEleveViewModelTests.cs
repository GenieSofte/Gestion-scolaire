using System;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Modale « Lier un tuteur existant » (RAPPORT.md §106) : un frère ou une sœur partage le tuteur déjà enregistré au lieu de créer un doublon.</summary>
public class LierTuteurEleveViewModelTests
{
    private static readonly Guid EleveId = Guid.NewGuid();

    private static TuteurLiable Liable(string prenom, string nom, string telephone = "+227 90 00 00 01") => new(Guid.NewGuid(), prenom, nom, "Père", telephone);

    private static async Task<(LierTuteurEleveViewModel Vm, FauxServiceFicheEleve Service, FauxEleveTuteurRepositoryFiche Liens, bool? Resultat)> CreerAsync(params TuteurLiable[] liables)
    {
        var service = new FauxServiceFicheEleve { TuteursLiables = [.. liables] };
        var liens = new FauxEleveTuteurRepositoryFiche();
        var vm = new LierTuteurEleveViewModel(EleveId, "Awa Kader", service, liens);
        await vm.ChargementRecherche;
        return (vm, service, liens, null);
    }

    [Fact]
    public async Task A_l_ouverture_les_tuteurs_deja_enregistres_sont_proposes()
    {
        var (vm, _, _, _) = await CreerAsync(Liable("Ibrahim", "Kader"), Liable("Mariama", "Issa"));

        Assert.Equal("Lier un tuteur à Awa Kader", vm.Titre);
        Assert.Equal(2, vm.Resultats.Count);
        Assert.False(vm.AUnMessageResultats);
    }

    [Fact]
    public async Task Aucun_tuteur_disponible_le_dit_et_oriente_vers_Ajouter()
    {
        var (vm, _, _, _) = await CreerAsync();

        Assert.Empty(vm.Resultats);
        Assert.Equal("Aucun autre tuteur n'est enregistré dans l'établissement. Utilisez « Ajouter » pour en créer un.", vm.MessageResultats);
        Assert.True(vm.AUnMessageResultats);
    }

    [Fact]
    public async Task La_recherche_transmet_le_terme_et_un_resultat_vide_nomme_le_terme()
    {
        var (vm, service, _, _) = await CreerAsync(Liable("Ibrahim", "Kader"));
        service.TuteursLiables = [];

        vm.Terme = "Zzz";
        await vm.ChargementRecherche;

        Assert.Equal("Zzz", service.DernierTermeTuteurs);
        Assert.Equal("Aucun tuteur ne correspond à « Zzz ».", vm.MessageResultats);
    }

    [Fact]
    public async Task Une_panne_de_recherche_donne_un_message_clair_sans_detail_technique()
    {
        var (vm, service, _, _) = await CreerAsync(Liable("Ibrahim", "Kader"));
        service.Pannes.Add("TuteursLiables");

        vm.Terme = "Ib";
        await vm.ChargementRecherche;

        Assert.Equal("La recherche n'a pas pu être faite. Réessayez.", vm.MessageResultats);
        Assert.DoesNotContain("Panne", vm.MessageResultats);
        Assert.Empty(vm.Resultats);
    }

    [Fact]
    public async Task Lier_sans_choisir_de_tuteur_est_refuse_avec_un_message()
    {
        var (vm, _, liens, _) = await CreerAsync(Liable("Ibrahim", "Kader"));

        await vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.Equal("Choisissez le tuteur à lier.", vm.SelectionErreur);
        Assert.Empty(liens.Liens);
    }

    [Fact]
    public async Task Lier_cree_le_lien_avec_le_contact_d_urgence_et_ferme_la_modale()
    {
        var tuteur = Liable("Ibrahim", "Kader");
        var (vm, _, liens, _) = await CreerAsync(tuteur);
        bool? resultat = null;
        vm.Rattacher(r => resultat = r);

        vm.Selection = tuteur;
        vm.ContactUrgence = true;
        await vm.ConfirmerCommand.ExecuteAsync(null);

        var lien = Assert.Single(liens.Liens);
        Assert.Equal((EleveId, tuteur.TuteurId, true), (lien.EleveId, lien.TuteurId, lien.ContactUrgence));
        Assert.True(resultat);
        Assert.Equal("Ibrahim Kader", vm.TuteurLie);
    }

    [Fact]
    public async Task Un_tuteur_deja_lie_est_refuse_avec_le_message_du_service()
    {
        var tuteur = Liable("Ibrahim", "Kader");
        var (vm, _, liens, _) = await CreerAsync(tuteur);
        liens.Echec = new DomainException("Ce tuteur est déjà lié à cet élève.");
        bool? resultat = null;
        vm.Rattacher(r => resultat = r);

        vm.Selection = tuteur;
        await vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.Equal("Impossible de lier ce tuteur : Ce tuteur est déjà lié à cet élève.", vm.MessageErreur);
        Assert.Null(resultat);
        Assert.False(vm.EstEnCours);
    }

    [Fact]
    public async Task Une_panne_inattendue_ne_montre_aucun_texte_technique()
    {
        var tuteur = Liable("Ibrahim", "Kader");
        var (vm, _, liens, _) = await CreerAsync(tuteur);
        liens.Echec = new InvalidOperationException("FOREIGN KEY constraint failed");

        vm.Selection = tuteur;
        await vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.Equal("Le tuteur n'a pas pu être lié. Aucune modification n'a été enregistrée. Réessayez.", vm.MessageErreur);
        Assert.DoesNotContain("FOREIGN", vm.MessageErreur);
    }

    [Fact]
    public async Task Annuler_ferme_sans_rien_creer()
    {
        var (vm, _, liens, _) = await CreerAsync(Liable("Ibrahim", "Kader"));
        bool? resultat = null;
        vm.Rattacher(r => resultat = r);

        vm.AnnulerCommand.Execute(null);

        Assert.False(resultat);
        Assert.Empty(liens.Liens);
    }

    [Fact]
    public async Task Choisir_un_tuteur_efface_l_erreur_de_selection()
    {
        var tuteur = Liable("Ibrahim", "Kader");
        var (vm, _, _, _) = await CreerAsync(tuteur);
        await vm.ConfirmerCommand.ExecuteAsync(null);
        Assert.NotNull(vm.SelectionErreur);

        vm.Selection = tuteur;

        Assert.Null(vm.SelectionErreur);
    }
}
