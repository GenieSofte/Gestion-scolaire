using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>« Importer des photos » (RAPPORT.md §127.6, lot 5) : chaque fichier porte le matricule de l'élève ; l'analyse dit ce qui va se passer
/// AVANT d'enregistrer, puis un rapport par fichier.</summary>
[Collection("État applicatif statique séquentiel")]
public class ImporterPhotosViewModelTests
{
    private static readonly EleveApiDto Awa = Eleve("CSB-0001", "Awa", "Kader");
    private static readonly EleveApiDto Moussa = Eleve("CSB-0002", "Moussa", "Garba");
    private static readonly EleveApiDto Ines = Eleve("csb-0003", "Inès", "Diallo");

    private static EleveApiDto Eleve(string matricule, string prenom, string nom) =>
        new(Guid.NewGuid(), matricule, prenom, nom, Guid.NewGuid(), true, "Féminin", new DateTime(2012, 4, 9), null, null, null, null);

    private sealed class FauxEleves : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EleveApiDto>>([Awa, Moussa, Ines]);
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private static (string, byte[]) Fichier(string nom) => (nom, [0xFF, 0xD8, 0xFF]);

    private static async Task AvecSessionAsync(Func<Task> test, params string[] permissions)
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", permissions.Length == 0 ? [CodesPermission.EleveModifier] : permissions);
            await test();
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public Task L_analyse_associe_chaque_fichier_a_son_eleve_par_le_matricule_sans_rien_enregistrer() => AvecSessionAsync(async () =>
    {
        var photos = new FauxServicePhotos(id => id == Moussa.Id ? "data:image/jpeg;base64,AA==" : null);
        var vm = new ImporterPhotosViewModel(new FauxEleves(), photos);

        await vm.AnalyserAsync([Fichier("CSB-0001.jpg"), Fichier("CSB-0002.JPG"), Fichier("CSB-0003.png"), Fichier("CSB-9999.jpg")]);

        Assert.True(vm.EstAnalyse);
        Assert.Empty(photos.Enregistrements);
        Assert.Equal(
            [("CSB-0001.jpg", EtatImportPhoto.Nouvelle), ("CSB-0002.JPG", EtatImportPhoto.Remplace), ("CSB-0003.png", EtatImportPhoto.Nouvelle),
             ("CSB-9999.jpg", EtatImportPhoto.Ignore)],
            vm.Lignes.Select(l => (l.NomFichier, l.Etat)));
        Assert.Equal("Aucun élève n'a le matricule « CSB-9999 » : renommez le fichier avec le matricule de l'élève.", vm.Lignes[3].Message);
        Assert.Equal("2 nouvelles photos · 1 remplacement · 1 fichier ignoré", vm.TexteResume);
        Assert.Equal("Importer 3 photos", vm.TexteImporter);
    });

    [Fact]
    public Task Importer_enregistre_les_photos_retenues_et_donne_un_rapport() => AvecSessionAsync(async () =>
    {
        var photos = new FauxServicePhotos();
        var vm = new ImporterPhotosViewModel(new FauxEleves(), photos);
        await vm.AnalyserAsync([Fichier("CSB-0001.jpg"), Fichier("CSB-0002.jpg")]);

        await vm.ImporterCommand.ExecuteAsync(null);

        Assert.Equal([Awa.Id, Moussa.Id], photos.Enregistrements.Select(e => e.EleveId).OrderBy(i => i == Awa.Id ? 0 : 1));
        Assert.True(vm.EstTermine);
        Assert.All(vm.Lignes, l => Assert.Equal("Photo enregistrée.", l.Message));
        Assert.Equal("2 photos enregistrées. Enregistré sur ce poste : envoyé au serveur à la prochaine synchronisation.", vm.TexteResume);
    });

    [Fact]
    public Task Une_image_refusee_ou_un_doublon_est_ignore_sans_bloquer_les_autres() => AvecSessionAsync(async () =>
    {
        var photos = new FauxServicePhotos { Refus = nom => nom.StartsWith("CSB-0002") ? "La photo est trop petite." : null };
        var vm = new ImporterPhotosViewModel(new FauxEleves(), photos);

        await vm.AnalyserAsync([Fichier("CSB-0001.jpg"), Fichier("CSB-0001.png"), Fichier("CSB-0002.jpg")]);

        Assert.Equal("Un autre fichier porte déjà ce matricule : un seul est importé.", vm.Lignes[1].Message);
        Assert.Equal("La photo est trop petite.", vm.Lignes[2].Message);
        Assert.Equal(1, vm.NombreImportables);
    });

    [Fact]
    public Task Sans_le_droit_de_modifier_la_fiche_une_photo_existante_n_est_pas_remplacee() => AvecSessionAsync(async () =>
    {
        var vm = new ImporterPhotosViewModel(new FauxEleves(), new FauxServicePhotos(id => id == Awa.Id ? "data:image/jpeg;base64,AA==" : null));

        await vm.AnalyserAsync([Fichier("CSB-0001.jpg")]);

        Assert.Equal(EtatImportPhoto.Ignore, vm.Lignes[0].Etat);
        Assert.Equal("L'élève a déjà une photo, et vous n'avez pas le droit de modifier sa fiche.", vm.Lignes[0].Message);
        Assert.False(vm.ImporterCommand.CanExecute(null));
    }, CodesPermission.EleveChangerStatut);

    [Fact]
    public Task Un_echec_d_enregistrement_est_dit_sur_la_ligne() => AvecSessionAsync(async () =>
    {
        var photos = new FauxServicePhotos { EchecEnregistrement = new GenieSoft.Domain.Exceptions.DomainException("Base indisponible.") };
        var vm = new ImporterPhotosViewModel(new FauxEleves(), photos);
        await vm.AnalyserAsync([Fichier("CSB-0001.jpg")]);

        await vm.ImporterCommand.ExecuteAsync(null);

        Assert.False(vm.Lignes[0].Reussi);
        Assert.StartsWith("Non enregistrée : ", vm.Lignes[0].Message);
        Assert.StartsWith("0 photo enregistrée · 1 échec.", vm.TexteResume);
    });

    [Fact]
    public Task Trop_de_fichiers_a_la_fois_sont_refuses_avec_la_marche_a_suivre() => AvecSessionAsync(async () =>
    {
        var vm = new ImporterPhotosViewModel(new FauxEleves(), new FauxServicePhotos());

        await vm.AnalyserAsync(Enumerable.Range(0, ImporterPhotosViewModel.FichiersMax + 1).Select(i => Fichier($"{i}.jpg")).ToList());

        Assert.Equal("501 fichiers choisis : 500 au plus à la fois. Importez classe par classe.", vm.MessageErreur);
        Assert.False(vm.EstAnalyse);
    });
}
