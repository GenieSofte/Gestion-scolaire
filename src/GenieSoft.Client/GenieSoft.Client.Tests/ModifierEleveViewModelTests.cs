using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre la rigueur ajoutée à ModifierEleveViewModel le 2026-10-02
/// (RAPPORT.md §39.16, même rigueur que ElevesNouveauViewModel — §39.13) :
/// validation vivante, bornes alignées sur le Domaine, Sexe en ComboBox
/// (plus de TextBox libre), Lieu de naissance/Établissement précédent/Photo
/// désormais éditables, message d'échec personnalisé — aucun test n'existait
/// pour ce ViewModel avant cette revue.
/// </summary>
public class ModifierEleveViewModelTests
{
    private sealed class FakeEleveRepository : IEleveRepository
    {
        public List<(Guid EleveId, ModifierEleveApiRequest Requete)> Modifications { get; } = [];
        public Exception? EchecModification { get; set; }

        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();

        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct)
        {
            if (EchecModification is not null) throw EchecModification;
            Modifications.Add((eleveId, requete));
            return Task.CompletedTask;
        }
    }

    private sealed class FakeServicePhotoEleve() : FauxServicePhotos(_ => "/photos/ancienne-photo.jpg");

    private static EleveLigne CreerEleveLigne() =>
        new(Guid.NewGuid(), "Fatima", "Souley", "MAT-001", actif: true,
            dateNaissance: new DateTime(2012, 3, 15), sexe: "Féminin",
            lieuNaissance: "Niamey", etablissementPrecedent: "École X", photoNomFichier: "ancienne-photo.jpg",
            adresse: "Quartier Boukoki, Niamey");

    [Fact]
    public void Constructeur_prerempli_tous_les_champs_depuis_leleve()
    {
        var vm = new ModifierEleveViewModel(CreerEleveLigne(), new FakeEleveRepository(), new FakeServicePhotoEleve());

        Assert.Equal("Fatima", vm.Prenom);
        Assert.Equal("Souley", vm.Nom);
        Assert.Equal(0, vm.SexeIndex);
        Assert.Equal("Niamey", vm.LieuNaissance);
        Assert.Equal("École X", vm.EtablissementPrecedent);
        Assert.Equal("Quartier Boukoki, Niamey", vm.Adresse);
        Assert.Equal("ancienne-photo.jpg", vm.PhotoNomFichier);
        Assert.Equal("/photos/ancienne-photo.jpg", vm.PhotoCheminApercu);
    }

    /// <summary>RAPPORT.md §39.16 : Sexe est désormais un ComboBox à 2 choix
    /// fixes — une valeur historique saisie librement avant cette revue ne
    /// correspond peut-être à aucun des deux.</summary>
    [Fact]
    public void Constructeur_retombe_sur_aucun_sexe_si_la_valeur_historique_ne_correspond_a_rien()
    {
        var eleve = new EleveLigne(Guid.NewGuid(), "Fatima", "Souley", "MAT-001", true, sexe: "Autre chose");
        var vm = new ModifierEleveViewModel(eleve, new FakeEleveRepository(), new FakeServicePhotoEleve());

        Assert.Equal(-1, vm.SexeIndex);
    }

    [Fact]
    public void Prenom_trop_long_est_signale_en_direct_puis_se_dissipe_une_fois_corrige()
    {
        var vm = new ModifierEleveViewModel(CreerEleveLigne(), new FakeEleveRepository(), new FakeServicePhotoEleve());

        vm.Prenom = new string('A', 101);
        Assert.NotNull(vm.PrenomErreur);

        vm.Prenom = "Fatima";
        Assert.Null(vm.PrenomErreur);
    }

    [Fact]
    public void Date_de_naissance_dans_le_futur_est_signalee_en_direct()
    {
        var vm = new ModifierEleveViewModel(CreerEleveLigne(), new FakeEleveRepository(), new FakeServicePhotoEleve());

        vm.DateNaissance = DateTimeOffset.Now.Date.AddDays(1);

        Assert.Equal("La date de naissance ne peut pas être dans le futur.", vm.DateNaissanceErreur);
    }

    [Fact]
    public void Date_de_naissance_vieille_de_plus_de_100_ans_est_signalee_en_direct()
    {
        var vm = new ModifierEleveViewModel(CreerEleveLigne(), new FakeEleveRepository(), new FakeServicePhotoEleve());

        vm.DateNaissance = DateTimeOffset.Now.Date.AddYears(-101);

        Assert.Equal("Cette date de naissance semble incorrecte.", vm.DateNaissanceErreur);
    }

    [Fact]
    public void Lieu_de_naissance_trop_long_est_signale_en_direct()
    {
        var vm = new ModifierEleveViewModel(CreerEleveLigne(), new FakeEleveRepository(), new FakeServicePhotoEleve());

        vm.LieuNaissance = new string('A', 101);

        Assert.Equal("Le lieu de naissance ne doit pas dépasser 100 caractères.", vm.LieuNaissanceErreur);
    }

    [Fact]
    public void Etablissement_precedent_trop_long_est_signale_en_direct()
    {
        var vm = new ModifierEleveViewModel(CreerEleveLigne(), new FakeEleveRepository(), new FakeServicePhotoEleve());

        vm.EtablissementPrecedent = new string('A', 151);

        Assert.Equal("L'établissement précédent ne doit pas dépasser 150 caractères.", vm.EtablissementPrecedentErreur);
    }

    /// <summary>RAPPORT.md §106 : l'adresse est facultative, bornée à 250 caractères, signalée en direct.</summary>
    [Fact]
    public void Adresse_trop_longue_est_signalee_en_direct_puis_se_dissipe()
    {
        var vm = new ModifierEleveViewModel(CreerEleveLigne(), new FakeEleveRepository(), new FakeServicePhotoEleve());

        vm.Adresse = new string('A', 251);
        Assert.Equal("L'adresse ne doit pas dépasser 250 caractères.", vm.AdresseErreur);

        vm.Adresse = new string('A', 250);
        Assert.Null(vm.AdresseErreur);
    }

    [Fact]
    public async Task Adresse_trop_longue_bloque_l_enregistrement()
    {
        var eleves = new FakeEleveRepository();
        var vm = new ModifierEleveViewModel(CreerEleveLigne(), eleves, new FakeServicePhotoEleve());

        vm.Adresse = new string('A', 251);
        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Empty(eleves.Modifications);
    }

    [Fact]
    public async Task Adresse_est_envoyee_nettoyee_et_un_champ_vide_l_efface()
    {
        var eleves = new FakeEleveRepository();
        var vm = new ModifierEleveViewModel(CreerEleveLigne(), eleves, new FakeServicePhotoEleve());

        vm.Adresse = "  Quartier Koira Kano  ";
        await vm.EnregistrerCommand.ExecuteAsync(null);
        vm.Adresse = "   ";
        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal("Quartier Koira Kano", eleves.Modifications[0].Requete.Adresse);
        Assert.Null(eleves.Modifications[1].Requete.Adresse);
    }

    /// <summary>RAPPORT.md §39.16 : Lieu de naissance/Établissement
    /// précédent/Photo sont désormais réellement envoyés — jusqu'alors
    /// capturés une seule fois à la création, jamais corrigeables.</summary>
    [Fact]
    public async Task EnregistrerAsync_envoie_tous_les_champs_puis_ferme_la_modale()
    {
        var eleve = CreerEleveLigne();
        var eleves = new FakeEleveRepository();
        var vm = new ModifierEleveViewModel(eleve, eleves, new FakeServicePhotoEleve());
        bool? resultat = null;
        vm.Rattacher(r => resultat = r);

        vm.LieuNaissance = "Zinder";

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Single(eleves.Modifications);
        var (eleveId, requete) = eleves.Modifications[0];
        Assert.Equal(eleve.Id, eleveId);
        Assert.Equal("Zinder", requete.LieuNaissance);
        Assert.Equal("École X", requete.EtablissementPrecedent);
        Assert.Equal("ancienne-photo.jpg", requete.PhotoNomFichier);
        Assert.True(resultat);
    }

    [Fact]
    public async Task Echec_de_lenregistrement_nomme_leleve_dans_le_message()
    {
        var eleves = new FakeEleveRepository { EchecModification = new AppelApiEchoueException("Erreur serveur.") };
        var vm = new ModifierEleveViewModel(CreerEleveLigne(), eleves, new FakeServicePhotoEleve());

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal("Impossible de modifier Fatima Souley : Erreur serveur.", vm.MessageErreur);
    }

    /// <summary>Reproduit un plantage réel signalé le 2026-10-24 : un utilisateur sans le droit
    /// `eleve.modifier` déclenche GardeDroits.Exiger côté ServiceElevesLocal, qui lève un
    /// DomainException — avant ce correctif, seul AppelApiEchoueException était attrapé ici, le
    /// DomainException remontait non géré et fermait toute l'application desktop.</summary>
    [Fact]
    public async Task Refus_de_permission_est_affiche_sans_planter_lapplication()
    {
        var eleves = new FakeEleveRepository { EchecModification = new GenieSoft.Domain.Exceptions.DomainException("Vous n'avez pas le droit de modifier un élève. Demandez à un administrateur de le faire.") };
        var vm = new ModifierEleveViewModel(CreerEleveLigne(), eleves, new FakeServicePhotoEleve());

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal(
            "Impossible de modifier Fatima Souley : Vous n'avez pas le droit de modifier un élève. Demandez à un administrateur de le faire.",
            vm.MessageErreur);
    }

    [Fact]
    public async Task DefinirPhotoAsync_montre_la_photo_normalisee_puis_l_enregistre_avec_la_fiche()
    {
        var photos = new FakeServicePhotoEleve();
        var ligne = CreerEleveLigne();
        var vm = new ModifierEleveViewModel(ligne, new FakeEleveRepository(), photos);

        await vm.DefinirPhotoAsync("photo.jpg", [0xFF, 0xD8, 0xFF]);

        Assert.Equal(ServicePhotoEleve.DataUri(FauxServicePhotos.Preparee), vm.PhotoCheminApercu);
        Assert.Empty(photos.Enregistrements); // rien n'est enregistré avant « Enregistrer »

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal((ligne.Id, FauxServicePhotos.Preparee), Assert.Single(photos.Enregistrements));
    }
}
