using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels.Documents;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GenieSoft.Client.Views.Documents;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre la réécriture du 2026-09-20 (recommandation UX/UI validée) :
/// DocumentsViewModel agrège désormais Reçus + Bulletins publiés + Documents
/// générés réels au lieu des 7 lignes figées de la première transcription.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class DocumentsViewModelTests
{
    private static readonly Guid IdEleve = Guid.NewGuid();
    private static readonly Guid IdClasse = Guid.NewGuid();
    private static readonly Guid IdAnnee = Guid.NewGuid();
    private static readonly Guid IdPeriode = Guid.NewGuid();
    private static readonly Guid IdInscription = Guid.NewGuid();

    private static readonly EleveApiDto Eleve = new(IdEleve, "NE-0107", "Aminata", "Souleymane", Guid.NewGuid(), true);
    private static readonly ClasseApiDto Classe = new(IdClasse, "3ème A", Guid.NewGuid(), null, IdAnnee, 40, CycleApi.College, TypeEnseignementApi.General, null);
    private static readonly InscriptionApiDto Inscription = new(IdInscription, IdEleve, IdAnnee, IdClasse, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive);
    private static readonly AnneeScolaireApiDto Annee = new(IdAnnee, "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 1));
    private static readonly PeriodeNotationApiDto Periode = new(IdPeriode, IdAnnee, "Trimestre 1", new DateTime(2026, 9, 1), new DateTime(2026, 12, 1), false, false);

    private sealed class FakeEleveRepository : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EleveApiDto>>([Eleve]);
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeClasseRepository : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<ClasseApiDto>>([Classe]);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeInscriptionRepository : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<InscriptionApiDto>>([Inscription]);
        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeRecuRepository(IReadOnlyList<RecuApiDto> recus) : IRecuRepository
    {
        public Task<IReadOnlyList<RecuApiDto>> ObtenirRecusAsync(CancellationToken ct) => Task.FromResult(recus);
    }

    private sealed class FakeBulletinRepository(IReadOnlyList<BulletinApiDto> bulletins) : IBulletinRepository
    {
        public Task<IReadOnlyList<BulletinApiDto>> ObtenirBulletinsAsync(Guid? classeId, Guid? periodeId, Guid? eleveId, CancellationToken ct) => Task.FromResult(bulletins);
        public Task GenererBulletinsAsync(Guid classeId, Guid periodeId, CancellationToken ct) => throw new NotSupportedException();
        public Task PublierBulletinAsync(Guid bulletinId, string? commentaireDirection, string? decision, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakePeriodeNotationRepository : IPeriodeNotationRepository
    {
        public Task<IReadOnlyList<PeriodeNotationApiDto>> ObtenirPeriodesNotationAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<PeriodeNotationApiDto>>([Periode]);
        public Task<Guid> CreerPeriodeNotationAsync(CreerPeriodeNotationApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierPeriodeNotationAsync(Guid periodeNotationId, ModifierPeriodeNotationApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverPeriodeNotationAsync(Guid periodeNotationId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeAnneeScolaireRepository : IAnneeScolaireRepository
    {
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>([Annee]);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
    }

    /// <summary>Le registre des cartes scolaires (lot 3) : lu par Documents, jamais écrit.</summary>
    private sealed class FauxRegistreCartes(IReadOnlyList<CarteScolaireLigne> cartes) : IServiceCartesScolaires
    {
        public Task<IReadOnlyList<CarteScolaireLigne>> ObtenirCartesEleveAsync(Guid eleveId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<CarteScolaireLigne>>(cartes.Where(c => c.EleveId == eleveId).ToList());
        public Task<IReadOnlyList<CarteScolaireLigne>> ObtenirCartesAsync(CancellationToken ct) => Task.FromResult(cartes);
        public Task<CarteScolaireLigne> EmettreAsync(Guid eleveId, Guid inscriptionId, Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
        public Task<CarteScolaireLigne> RemplacerAsync(Guid carteId, string? motif, CancellationToken ct) => throw new NotSupportedException();
        public Task DeclarerPerdueAsync(Guid carteId, string? motif, CancellationToken ct) => throw new NotSupportedException();
        public Task ConsignerReimpressionAsync(Guid carteId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeDocumentGenereRepository(List<DocumentGenereApiDto> documents) : IDocumentGenereRepository
    {
        public Guid? DernierSupprime { get; private set; }

        public Task<IReadOnlyList<DocumentGenereApiDto>> ObtenirDocumentsGeneresAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<DocumentGenereApiDto>>(documents);

        public Task<Guid> CreerDocumentGenereAsync(CreerDocumentGenereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();

        public Task SupprimerDocumentGenereAsync(Guid id, CancellationToken ct)
        {
            DernierSupprime = id;
            documents.RemoveAll(d => d.Id == id);
            return Task.CompletedTask;
        }
    }

    private static DocumentsViewModel CreerViewModel(
        IReadOnlyList<RecuApiDto>? recus = null, IReadOnlyList<BulletinApiDto>? bulletins = null,
        IReadOnlyList<DocumentGenereApiDto>? documentsGeneres = null, FakeDocumentGenereRepository? repositoryDocumentsGeneres = null,
        FauxEtablissement? etablissement = null, IReadOnlyList<CarteScolaireLigne>? cartes = null)
        => new(
            new FakeEleveRepository(), new FakeClasseRepository(), new FakeInscriptionRepository(),
            new FakeRecuRepository(recus ?? []), new FakeBulletinRepository(bulletins ?? []),
            new FakePeriodeNotationRepository(), new FakeAnneeScolaireRepository(),
            repositoryDocumentsGeneres ?? new FakeDocumentGenereRepository((documentsGeneres ?? []).ToList()),
            etablissement ?? new FauxEtablissement(), new FauxRegistreCartes(cartes ?? []));

    private static async Task AttendreChargementAsync(DocumentsViewModel vm)
    {
        for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);
    }

    [Fact]
    public async Task Chargement_agrege_recus_bulletins_publies_et_documents_generes()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var recus = new List<RecuApiDto> { new(Guid.NewGuid(), "REC-2026-000042", IdEleve, null, 60000m, null, new DateTime(2026, 9, 2), null, false, null) };
            var bulletinPublie = new BulletinApiDto(Guid.NewGuid(), IdInscription, IdPeriode, IdEleve, IdClasse, 1, StatutBulletinApi.Publie, [], null);
            var bulletinBrouillon = new BulletinApiDto(Guid.NewGuid(), IdInscription, IdPeriode, IdEleve, IdClasse, 1, StatutBulletinApi.Genere, [], null);
            var documentGenere = new DocumentGenereApiDto(Guid.NewGuid(), IdEleve, "certificat_scolarite", null, new DateTime(2026, 9, 1), null);

            var vm = CreerViewModel(recus, [bulletinPublie, bulletinBrouillon], [documentGenere]);
            await AttendreChargementAsync(vm);

            Assert.Null(vm.ErreurChargement);
            Assert.Equal(3, vm.Lignes.Count);
            Assert.Contains(vm.Lignes, l => l.Type == TypeDocument.Recu && l.Nom == "Reçu N° REC-2026-000042");
            Assert.Contains(vm.Lignes, l => l.Type == TypeDocument.Bulletin);
            Assert.Contains(vm.Lignes, l => l.Type == TypeDocument.Certificat);
            Assert.All(vm.Lignes, l => Assert.Equal("Aminata Souleymane", l.NomEleve));
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Filtre_de_type_ne_retient_que_le_type_choisi()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var recus = new List<RecuApiDto> { new(Guid.NewGuid(), "REC-2026-000042", IdEleve, null, 60000m, null, new DateTime(2026, 9, 2), null, false, null) };
            var documentGenere = new DocumentGenereApiDto(Guid.NewGuid(), IdEleve, "certificat_scolarite", null, new DateTime(2026, 9, 1), null);

            var vm = CreerViewModel(recus, documentsGeneres: [documentGenere]);
            await AttendreChargementAsync(vm);

            vm.OptionFiltreTypeSelectionnee = vm.OptionsFiltreType[2]; // "Reçus"

            Assert.Single(vm.Lignes);
            Assert.Equal(TypeDocument.Recu, vm.Lignes[0].Type);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>Point 14.3 (RAPPORT.md §124) : « Attestation » n'existe plus, mais un document déjà généré avec l'ancien code
    /// (« attestation_scolarite ») ne doit pas disparaître en silence de l'écran : il s'affiche comme un certificat.</summary>
    [Fact]
    public async Task Une_ancienne_attestation_reste_visible_comme_un_certificat()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var ancienne = new DocumentGenereApiDto(Guid.NewGuid(), IdEleve, "attestation_scolarite", null, new DateTime(2026, 9, 1), null);
            var vm = CreerViewModel(documentsGeneres: [ancienne]);
            await AttendreChargementAsync(vm);

            var ligne = Assert.Single(vm.Lignes);
            Assert.Equal(TypeDocument.Certificat, ligne.Type);
            Assert.Equal("Certificat de scolarité", ligne.Nom);
            Assert.Equal(ancienne.Id, ligne.Id); // La suppression vise bien le document d'origine.
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Le_filtre_de_type_ne_propose_plus_les_attestations()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = CreerViewModel();
            await AttendreChargementAsync(vm);

            Assert.Equal(["Tous les types", "Bulletins", "Reçus", "Certificats", "Cartes scolaires"], vm.OptionsFiltreType.Select(o => o.Libelle));
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    // =====================================================================================================
    // Point 14.4 (RAPPORT.md §124) : le certificat de scolarité d'une ligne s'exporte en PDF ou en Word, ou s'imprime
    // =====================================================================================================

    [Fact]
    public async Task Une_ligne_certificat_s_exporte_en_PDF_ou_en_Word()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var certificat = new DocumentGenereApiDto(Guid.NewGuid(), IdEleve, "certificat_scolarite", null, new DateTime(2026, 9, 1), null);
            var vm = CreerViewModel(documentsGeneres: [certificat]);
            await AttendreChargementAsync(vm);

            var ligneCertificat = vm.Lignes.Single(l => l.Type == TypeDocument.Certificat);
            Assert.True(ligneCertificat.EstCertificat);
            Assert.True(ligneCertificat.EstTelechargeable); // « Supprimer » reste proposé

            var pdf = await vm.PreparerExportCertificatAsync(ligneCertificat, FormatExportBulletin.Pdf);
            var word = await vm.PreparerExportCertificatAsync(ligneCertificat, FormatExportBulletin.Word);

            Assert.Equal("certificat-de-scolarite-souleymane-aminata-annee-scolaire-2026-2027.pdf", pdf!.NomFichier);
            Assert.EndsWith(".docx", word!.NomFichier);
            Assert.Equal("SOULEYMANE Aminata", pdf.Document.NomEleve);
            Assert.Contains(pdf.Document.Paragraphes, p => p.Texte.Contains("en classe de 3ème A, au titre de l'année scolaire 2026-2027", StringComparison.Ordinal));
            Assert.Equal("COMPLEXE SCOLAIRE LE SAHEL", pdf.Document.Entete.NomEcole);
            Assert.Null(vm.MessageErreurAction);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Un_eleve_sans_inscription_n_a_pas_de_certificat_et_l_ecran_le_dit()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var certificat = new DocumentGenereApiDto(Guid.NewGuid(), IdEleve, "certificat_scolarite", null, new DateTime(2026, 9, 1), null);
            var vm = new DocumentsViewModel(
                new FakeEleveRepository(), new FakeClasseRepository(), new SansInscriptionRepository(), new FakeRecuRepository([]),
                new FakeBulletinRepository([]), new FakePeriodeNotationRepository(), new FakeAnneeScolaireRepository(),
                new FakeDocumentGenereRepository([certificat]), new FauxEtablissement(), new FauxRegistreCartes([]));
            await AttendreChargementAsync(vm);

            var export = await vm.PreparerExportCertificatAsync(vm.Lignes.Single(), FormatExportBulletin.Pdf);

            Assert.Null(export);
            Assert.Equal("Aminata Souleymane n'est inscrit(e) dans aucune classe : son certificat de scolarité ne peut pas être établi.", vm.MessageErreurAction);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>Signalement du 2026-10-30 : « Ce certificat en PDF / en Word / Imprimer » ne faisait rien, sans aucun message. Le clic refermait
    /// le menu puis lisait la ligne sur le bouton cliqué ; or un menu refermé n'hérite plus du contexte de la ligne, et le code s'arrêtait en
    /// silence. Vrai écran, vrai menu, vrai clic : la demande doit atteindre le ViewModel, qui dit ici pourquoi le certificat ne peut pas être établi.</summary>
    [AvaloniaFact]
    public async Task Le_menu_d_une_ligne_certificat_transmet_bien_la_ligne_cliquee()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var certificat = new DocumentGenereApiDto(Guid.NewGuid(), IdEleve, "certificat_scolarite", null, new DateTime(2026, 9, 1), null);
            var vm = new DocumentsViewModel(
                new FakeEleveRepository(), new FakeClasseRepository(), new SansInscriptionRepository(), new FakeRecuRepository([]),
                new FakeBulletinRepository([]), new FakePeriodeNotationRepository(), new FakeAnneeScolaireRepository(),
                new FakeDocumentGenereRepository([certificat]), new FauxEtablissement(), new FauxRegistreCartes([]));
            await AttendreChargementAsync(vm);
            var fenetre = new Window { Width = 1400, Height = 900, Content = new DocumentsView { DataContext = vm } };
            fenetre.Show();
            fenetre.UpdateLayout();

            var menu = fenetre.GetVisualDescendants().OfType<Button>()
                .Single(b => ToolTip.GetTip(b) as string == "Télécharger ou imprimer le certificat" && b.IsEffectivelyVisible);
            menu.Flyout!.ShowAt(menu);
            fenetre.UpdateLayout();
            var pdf = ((Control)((Flyout)menu.Flyout).Content!).GetLogicalDescendants().OfType<Button>()
                .Single(b => b.GetLogicalDescendants().OfType<TextBlock>().Any(t => t.Text == "Ce certificat en PDF"));

            pdf.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            for (var i = 0; i < 50 && vm.MessageErreurAction is null; i++)
            {
                Dispatcher.UIThread.RunJobs();
                await Task.Delay(10);
            }

            Assert.Equal("Aminata Souleymane n'est inscrit(e) dans aucune classe : son certificat de scolarité ne peut pas être établi.", vm.MessageErreurAction);
            fenetre.Close();
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Une_panne_de_l_identite_de_l_etablissement_est_dite_sans_exporter()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var certificat = new DocumentGenereApiDto(Guid.NewGuid(), IdEleve, "certificat_scolarite", null, new DateTime(2026, 9, 1), null);
            var etablissement = new FauxEtablissement();
            var vm = CreerViewModel(documentsGeneres: [certificat], etablissement: etablissement);
            await AttendreChargementAsync(vm);
            etablissement.EchecLecture = new AppelApiEchoueException("Identité de l'établissement illisible.");

            var export = await vm.PreparerExportCertificatAsync(vm.Lignes.Single(), FormatExportBulletin.Word);

            Assert.Null(export);
            Assert.Equal("Identité de l'établissement illisible.", vm.MessageErreurAction);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Le_suivi_de_l_export_alimente_les_bandeaux_de_l_ecran()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = CreerViewModel();
            await AttendreChargementAsync(vm);

            vm.SignalerAvancement("Création du PDF…");
            Assert.True(vm.EstExportEnCours);
            Assert.Equal("Création du PDF…", vm.AvancementExport);
            vm.SignalerAvancement(null);
            Assert.False(vm.EstExportEnCours);

            vm.SignalerEchecExport("Le fichier n'a pas pu être enregistré.");
            Assert.Equal("Le fichier n'a pas pu être enregistré.", vm.MessageErreurAction);
            Assert.Null(vm.MessageConfirmation);

            vm.ConfirmerExport("Le certificat est enregistré.");
            Assert.Equal("Le certificat est enregistré.", vm.MessageConfirmation);
            Assert.Null(vm.MessageErreurAction);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    private sealed class SansInscriptionRepository : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<InscriptionApiDto>>([]);
        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    // =====================================================================================================
    // Lot 3 de la carte scolaire (RAPPORT.md §127.6-C) : le registre des cartes dans Documents
    // =====================================================================================================

    [Fact]
    public async Task Le_filtre_Cartes_scolaires_montre_le_registre_et_Voir_ouvre_la_carte_de_l_eleve()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var remplacee = new CarteScolaireLigne(Guid.NewGuid(), IdEleve, IdAnnee, 1, "NE-0107 · 26 · 1", GenieSoft.Domain.Enums.StatutCarteScolaire.Remplacee,
                new DateTime(2026, 9, 3, 8, 0, 0, DateTimeKind.Utc), "Moussa Garba", "Abîmée", new DateTime(2026, 10, 1, 8, 0, 0, DateTimeKind.Utc));
            var valable = new CarteScolaireLigne(Guid.NewGuid(), IdEleve, IdAnnee, 2, "NE-0107 · 26 · 2", GenieSoft.Domain.Enums.StatutCarteScolaire.Valable,
                new DateTime(2026, 10, 1, 8, 0, 0, DateTimeKind.Utc), "Moussa Garba", null, null);
            var certificat = new DocumentGenereApiDto(Guid.NewGuid(), IdEleve, "certificat_scolarite", null, new DateTime(2026, 9, 1), null);
            var vm = CreerViewModel(documentsGeneres: [certificat], cartes: [remplacee, valable]);
            await AttendreChargementAsync(vm);

            vm.OptionFiltreTypeSelectionnee = vm.OptionsFiltreType.Single(o => o.Valeur == TypeDocument.CarteScolaire);

            Assert.Equal(["Carte n° NE-0107 · 26 · 2 · Valable", "Carte n° NE-0107 · 26 · 1 · Remplacée"], vm.Lignes.Select(l => l.Nom));
            var ligne = vm.Lignes[0];
            Assert.Equal("Aminata Souleymane · 3ème A", ligne.Eleve);
            Assert.True(ligne.EstConsultable);
            Assert.False(ligne.EstTelechargeable); // une carte du registre ne se supprime pas d'ici
            Assert.Equal("Établie par Moussa Garba", ligne.Detail);

            string? route = null;
            vm.NavigationDemandee += (_, r) => route = r;
            vm.VoirCommand.Execute(ligne);

            Assert.Equal("eleves-carte-scolaire", route);
            Assert.Equal(IdEleve, ContexteDocumentEleve.Prochain!.Id);
        }
        finally
        {
            ContexteDocumentEleve.Prochain = null;
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Une_ancienne_carte_generee_sans_numero_ouvre_aussi_la_vraie_carte()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var ancienne = new DocumentGenereApiDto(Guid.NewGuid(), IdEleve, "carte_scolaire", null, new DateTime(2026, 9, 1), null);
            var vm = CreerViewModel(documentsGeneres: [ancienne]);
            await AttendreChargementAsync(vm);

            var ligne = Assert.Single(vm.Lignes);
            Assert.True(ligne.EstConsultable);
            Assert.True(ligne.EstTelechargeable); // « Supprimer » reste proposé pour ce document généré

            vm.VoirCommand.Execute(ligne);
            Assert.Equal(IdEleve, ContexteDocumentEleve.Prochain!.Id);
        }
        finally
        {
            ContexteDocumentEleve.Prochain = null;
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Voir_un_recu_pose_le_contexte_et_navigue()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var recus = new List<RecuApiDto> { new(Guid.NewGuid(), "REC-2026-000042", IdEleve, null, 60000m, null, new DateTime(2026, 9, 2), null, false, null) };
            var vm = CreerViewModel(recus);
            await AttendreChargementAsync(vm);

            string? cleNavigation = null;
            vm.NavigationDemandee += (_, cle) => cleNavigation = cle;

            var ligne = Assert.Single(vm.Lignes);
            vm.VoirCommand.Execute(ligne);

            Assert.Equal("recu", cleNavigation);
            Assert.Equal(recus[0].Id, ContexteRecu.Prochain);
            ContexteRecu.Prochain = null;
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task ConstruireExportCsv_ne_contient_que_les_lignes_selectionnees()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var recus = new List<RecuApiDto>
            {
                new(Guid.NewGuid(), "REC-2026-000042", IdEleve, null, 60000m, null, new DateTime(2026, 9, 2), null, false, null),
            };
            var documentGenere = new DocumentGenereApiDto(Guid.NewGuid(), IdEleve, "certificat_scolarite", null, new DateTime(2026, 9, 1), null);

            var vm = CreerViewModel(recus, documentsGeneres: [documentGenere]);
            await AttendreChargementAsync(vm);

            var ligneRecu = vm.Lignes.Single(l => l.Type == TypeDocument.Recu);
            ligneRecu.EstSelectionne = true;

            var (_, contenu) = vm.ConstruireExportCsv();
            var texte = System.Text.Encoding.UTF8.GetString(contenu);

            Assert.Contains("REC-2026-000042", texte);
            Assert.DoesNotContain("Certificat", texte);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Supprimer_un_document_genere_le_retire_et_affiche_un_message_de_confirmation()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var documentGenere = new DocumentGenereApiDto(Guid.NewGuid(), IdEleve, "certificat_scolarite", null, new DateTime(2026, 9, 1), null);
            var repository = new FakeDocumentGenereRepository([documentGenere]);
            var vm = CreerViewModel(repositoryDocumentsGeneres: repository);
            await AttendreChargementAsync(vm);

            var ligne = Assert.Single(vm.Lignes);

            // SupprimerAsync attend que la modale de confirmation se ferme (ServiceModal.ConfirmerAsync) :
            // ne pas l'attendre tout de suite, même patron qu'ElevesListeViewModelReactivationTests.
            var tache = vm.SupprimerCommand.ExecuteAsync(ligne);
            var confirmation = Assert.IsType<GenieSoft.Client.ViewModels.Modals.ConfirmationViewModel>(ServiceModal.Instance.ModalActif);
            await confirmation.ConfirmerCommand.ExecuteAsync(null);
            await tache;

            Assert.Equal(documentGenere.Id, repository.DernierSupprime);
            Assert.Empty(vm.Lignes);
            Assert.NotNull(vm.MessageConfirmation);
        }
        finally
        {
            if (ServiceModal.Instance.ModalActif is GenieSoft.Client.ViewModels.Modals.ConfirmationViewModel modalRestante)
                modalRestante.AnnulerCommand.Execute(null);
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Pagination_limite_a_20_lignes_par_page()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var documents = Enumerable.Range(0, 25)
                .Select(i => new DocumentGenereApiDto(Guid.NewGuid(), IdEleve, "certificat_scolarite", null, new DateTime(2026, 9, 1).AddDays(i), null))
                .ToList();

            var vm = CreerViewModel(documentsGeneres: documents);
            await AttendreChargementAsync(vm);

            Assert.Equal(25, vm.Lignes.Count);
            Assert.Equal(20, vm.LignesAffichees.Count);
            Assert.Equal(2, vm.NombreDePages);

            vm.PageSuivanteCommand.Execute(null);

            Assert.Equal(2, vm.PageActuelle);
            Assert.Equal(5, vm.LignesAffichees.Count);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>Boutons d'écriture masqués sans le droit du service local (2026-10-30) : un compte qui consulte ne voit pas ce qu'il ne peut pas faire.</summary>
    [Fact]
    public void Generer_et_supprimer_sont_masques_sans_leur_droit()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = CreerViewModel();
            Assert.False(vm.PeutGenerer);
            Assert.False(vm.PeutSupprimer);

            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", [CodesPermission.DocumentGenereCreer, CodesPermission.DocumentGenereSupprimer]);
            vm = CreerViewModel();
            Assert.True(vm.PeutGenerer);
            Assert.True(vm.PeutSupprimer);
        }
        finally { SessionUtilisateur.Fermer(); }
    }
}
