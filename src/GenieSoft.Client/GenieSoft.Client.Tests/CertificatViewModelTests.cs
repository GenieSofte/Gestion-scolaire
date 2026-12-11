using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels.Documents;
using GenieSoft.Client.ViewModels.Eleves;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>L'écran « Certificat de scolarité » (Point 14.4, RAPPORT.md §124) : le certificat d'un élève réel et inscrit, écrit d'après l'identité de
/// l'établissement ; plus d'élève de secours « Aminata Souleymane » quand rien n'est sélectionné. Exportable en PDF et en Word, imprimable.</summary>
[Collection("État applicatif statique séquentiel")]
public class CertificatViewModelTests
{
    private static readonly EleveApiDto Aminata = DocumentsAdministratifsTests.Aminata;

    private sealed class FauxEleves(IReadOnlyList<EleveApiDto> eleves) : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct) => Task.FromResult(eleves);
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FauxInscriptions(IReadOnlyList<InscriptionApiDto> inscriptions) : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct) => Task.FromResult(inscriptions);
        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FauxClasses : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<ClasseApiDto>>([DocumentsAdministratifsTests.Classe]);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException();
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FauxAnnees : IAnneeScolaireRepository
    {
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>([DocumentsAdministratifsTests.Annee]);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
    }

    private static InscriptionApiDto Inscription() => new(
        Guid.NewGuid(), Aminata.Id, DocumentsAdministratifsTests.Annee.Id, DocumentsAdministratifsTests.Classe.Id,
        TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive);

    /// <summary>Ouvre le certificat comme le fait la fiche élève : l'élève est posé dans le contexte de navigation avant la création de l'écran.</summary>
    private static async Task<CertificatViewModel> OuvrirAsync(
        bool inscrit = true, bool eleveConnu = true, bool avecContexte = true, FauxEtablissement? etablissement = null)
    {
        ContexteDocumentEleve.Prochain = avecContexte ? new EleveLigne(Aminata.Id, Aminata.Prenom, Aminata.Nom, Aminata.NumeroMatricule, true) : null;
        var vm = new CertificatViewModel(
            new FauxEleves(eleveConnu ? [Aminata] : []), new FauxInscriptions(inscrit ? [Inscription()] : []), new FauxClasses(), new FauxAnnees(),
            etablissement ?? new FauxEtablissement());
        for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);
        return vm;
    }

    private static async Task AvecSessionAsync(Func<Task> test)
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            await test();
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteDocumentEleve.Prochain = null;
        }
    }

    [Fact]
    public Task Le_certificat_est_ecrit_pour_l_eleve_consulte() => AvecSessionAsync(async () =>
    {
        var vm = await OuvrirAsync();

        Assert.Null(ContexteDocumentEleve.Prochain); // Lu une seule fois, comme les autres contextes de navigation.
        Assert.Null(vm.ErreurChargement);
        Assert.True(vm.AfficherDocument);
        var document = vm.Document!;
        Assert.Equal("SOULEYMANE Aminata", document.NomEleve);
        Assert.Equal("COMPLEXE SCOLAIRE LE SAHEL", document.Entete.NomEcole);
        Assert.Contains(document.Paragraphes, p => p.Texte.Contains("en classe de 3ème A, au titre de l'année scolaire 2026-2027", StringComparison.Ordinal));
        Assert.Equal("Directeur", document.Fonction);
        Assert.Equal("Amadou Sahel", document.Nom);
        Assert.Equal(["Élèves", "Aminata Souleymane", "Certificat de scolarité"], vm.FilAriane.Select(m => m.Texte));
    });

    [Fact]
    public Task Sans_eleve_selectionne_l_ecran_le_dit_au_lieu_d_inventer_un_eleve() => AvecSessionAsync(async () =>
    {
        var vm = await OuvrirAsync(avecContexte: false);

        Assert.StartsWith("Aucun élève sélectionné", vm.ErreurChargement);
        Assert.Null(vm.Document);
        Assert.False(vm.AfficherDocument);
        Assert.False(vm.PeutExporter);
        Assert.Equal(["Élèves", "Certificat de scolarité"], vm.FilAriane.Select(m => m.Texte));
    });

    [Fact]
    public Task Un_eleve_sans_inscription_n_a_pas_de_certificat() => AvecSessionAsync(async () =>
    {
        var vm = await OuvrirAsync(inscrit: false);

        Assert.Equal(
            "Aminata Souleymane n'est inscrit(e) dans aucune classe : son certificat de scolarité ne peut pas être établi. Inscrivez d'abord l'élève.",
            vm.ErreurChargement);
        Assert.Null(vm.Document);
        Assert.Null(vm.PreparerExport(FormatExportBulletin.Pdf));
    });

    [Fact]
    public Task Un_eleve_introuvable_est_dit() => AvecSessionAsync(async () =>
    {
        var vm = await OuvrirAsync(eleveConnu: false);

        Assert.Equal("Cet élève est introuvable.", vm.ErreurChargement);
        Assert.Null(vm.Document);
    });

    [Fact]
    public Task Une_panne_de_l_identite_de_l_etablissement_est_dite() => AvecSessionAsync(async () =>
    {
        var vm = await OuvrirAsync(etablissement: new FauxEtablissement { EchecLecture = new AppelApiEchoueException("Identité de l'établissement illisible.") });

        Assert.Equal("Identité de l'établissement illisible.", vm.ErreurChargement);
        Assert.Null(vm.Document);
    });

    [Fact]
    public Task Exporter_et_imprimer_preparent_le_certificat_affiche() => AvecSessionAsync(async () =>
    {
        var vm = await OuvrirAsync();

        var pdf = vm.PreparerExport(FormatExportBulletin.Pdf);
        var word = vm.PreparerExport(FormatExportBulletin.Word);

        Assert.True(vm.PeutExporter);
        Assert.Equal("certificat-de-scolarite-souleymane-aminata-annee-scolaire-2026-2027.pdf", pdf!.NomFichier);
        Assert.EndsWith(".docx", word!.NomFichier);
        Assert.Same(vm.Document, pdf.Document);
        Assert.Equal("Le certificat de scolarité de SOULEYMANE Aminata", pdf.Sujet);
    });

    [Fact]
    public Task Pendant_un_export_les_boutons_attendent_et_les_messages_se_suivent() => AvecSessionAsync(async () =>
    {
        var vm = await OuvrirAsync();

        vm.SignalerAvancement("Création du PDF…");
        Assert.True(vm.EstExportEnCours);
        Assert.False(vm.PeutExporter);
        Assert.Null(vm.PreparerExport(FormatExportBulletin.Word));

        vm.SignalerAvancement(null);
        Assert.True(vm.PeutExporter);

        vm.SignalerEchecExport("Ce dossier est protégé en écriture.");
        Assert.Equal("Ce dossier est protégé en écriture.", vm.MessageErreurExport);
        Assert.Null(vm.MessageConfirmation);

        vm.ConfirmerExport("Le certificat est enregistré.");
        Assert.Equal("Le certificat est enregistré.", vm.MessageConfirmation);
        Assert.Null(vm.MessageErreurExport);

        vm.FermerMessageCommand.Execute(null);
        Assert.Null(vm.MessageConfirmation);
    });

    [Fact]
    public Task Retour_a_la_fiche_rouvre_la_fiche_du_meme_eleve() => AvecSessionAsync(async () =>
    {
        var vm = await OuvrirAsync();
        string? destination = null;
        vm.NavigationDemandee += (_, cible) => destination = cible;

        vm.RetourFicheCommand.Execute(null);

        Assert.Equal("eleves-fiche", destination);
        // La fiche doit recevoir l'élève : sans lui, elle s'ouvrait vide (« Élève », « ? », « — »), signalé le 2026-10-27.
        Assert.Equal("Aminata Souleymane", ContexteFicheEleve.Prochain?.Nom);
        ContexteFicheEleve.Prochain = null;
    });

    [Fact]
    public Task Fil_d_Ariane_Eleves_ramene_a_la_liste_et_le_nom_a_la_fiche() => AvecSessionAsync(async () =>
    {
        var vm = await OuvrirAsync();
        string? destination = null;
        vm.NavigationDemandee += (_, cible) => destination = cible;

        vm.MaillonFilArianeCommand.Execute(vm.FilAriane[0]);
        Assert.Equal("eleves", destination);

        vm.MaillonFilArianeCommand.Execute(vm.FilAriane[1]);
        Assert.Equal("eleves-fiche", destination);
        ContexteFicheEleve.Prochain = null;
    });

    [AvaloniaFact]
    public void ConstructeurParameterless_resout_via_le_conteneur_sans_exception()
    {
        ContexteDocumentEleve.Prochain = null;

        var vm = new CertificatViewModel();

        Assert.NotNull(vm);
    }
}
