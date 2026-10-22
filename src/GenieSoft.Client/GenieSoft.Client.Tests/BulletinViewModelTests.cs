using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Documents;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Domain.Bulletins;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// L'écran « Bulletin » (RAPPORT.md §116) : l'identité vient du bulletin généré (ContexteBulletin.Prochain), et toute la
/// page A4 vient du calcul du moteur sur le poste (IServiceApercuBulletin) — points, totaux, moyenne, rang. Historique :
/// la réécriture du 2026-09-20 avait remplacé « Aminata Souleymane » figée par l'élève réel ; ces tests en gardent le
/// fil (mêmes données).
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class BulletinViewModelTests
{
    private static readonly Guid IdBulletin = Guid.NewGuid();
    private static readonly Guid IdEleve = Guid.NewGuid();
    private static readonly Guid IdClasse = Guid.NewGuid();
    private static readonly Guid IdPeriode = Guid.NewGuid();
    private static readonly Guid IdAnnee = Guid.NewGuid();

    /// <summary>Moyenne enregistrée à la génération et décision : configurables par test.</summary>
    private sealed class FakeBulletinRepository(decimal? moyenneEnregistree = 12.86m, string? decision = null) : IBulletinRepository
    {
        public Guid? DernierBulletinPublie { get; private set; }

        public Task<IReadOnlyList<BulletinApiDto>> ObtenirBulletinsAsync(Guid? classeId, Guid? periodeId, Guid? eleveId, CancellationToken ct)
            => Task.FromResult<IReadOnlyList<BulletinApiDto>>([
                new BulletinApiDto(IdBulletin, Guid.NewGuid(), IdPeriode, IdEleve, IdClasse, 1, StatutBulletinApi.Genere, [],
                    new SyntheseBulletinApiDto(Guid.NewGuid(), moyenneEnregistree, 11.9m, 1, 1, null, decision))
            ]);

        public Task GenererBulletinsAsync(Guid classeId, Guid periodeId, CancellationToken ct) => throw new NotSupportedException();

        public Task PublierBulletinAsync(Guid bulletinId, string? commentaireDirection, string? decision, CancellationToken ct)
        {
            DernierBulletinPublie = bulletinId;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeEleveRepository : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EleveApiDto>>([new EleveApiDto(IdEleve, "NE-0107", "Aminata", "Souleymane", Guid.NewGuid(), true, "F")]);
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeClasseRepository : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ClasseApiDto>>([new ClasseApiDto(IdClasse, "3ème A", Guid.NewGuid(), null, IdAnnee, 40, CycleApi.College, TypeEnseignementApi.General, null)]);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakePeriodeNotationRepository : IPeriodeNotationRepository
    {
        public Task<IReadOnlyList<PeriodeNotationApiDto>> ObtenirPeriodesNotationAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<PeriodeNotationApiDto>>([new PeriodeNotationApiDto(IdPeriode, IdAnnee, "Trimestre 1", DateTime.Today, DateTime.Today.AddMonths(3), false, true)]);
        public Task<Guid> CreerPeriodeNotationAsync(CreerPeriodeNotationApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierPeriodeNotationAsync(Guid periodeNotationId, ModifierPeriodeNotationApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverPeriodeNotationAsync(Guid periodeNotationId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeAnneeScolaireRepository : IAnneeScolaireRepository
    {
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>([new AnneeScolaireApiDto(IdAnnee, "2026-2027", DateTime.Today.AddMonths(-2), DateTime.Today.AddMonths(8))]);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
    }

    /// <summary>Établissement proche d'une installation réelle minimale : nom et ville renseignés, signataire absent.</summary>
    private sealed class FakeEtablissementRepository : IEtablissementRepository
    {
        public EtablissementApiDto Etablissement { get; set; } = new(
            Guid.NewGuid(), "Lycée Moderne de Test", SecteurApi.Public, "Niamey", "Niamey", null, null, null, null, null, null,
            10m, 7, 50, false, false);
        public Task<EtablissementApiDto> ObtenirEtablissementAsync(CancellationToken ct) => Task.FromResult(Etablissement);
        public Task ModifierIdentiteAsync(ModifierIdentiteEtablissementApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierParametresAcademiquesAsync(ModifierParametresAcademiquesEtablissementApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    /// <summary>Professeur principal de la classe (RAPPORT.md §114, E9) : une affectation marquée « professeur principal ».</summary>
    private static readonly Guid IdEnseignantPrincipal = Guid.NewGuid();

    private sealed class FakeAffectationRepository : IAffectationEnseignantRepository
    {
        public Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AffectationEnseignantApiDto>>([
                new AffectationEnseignantApiDto(Guid.NewGuid(), IdEnseignantPrincipal, IdClasse, Guid.NewGuid(), IdAnnee, null, null, true)]);
        public Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAffectationEnseignantAsync(Guid affectationEnseignantId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeEnseignantRepository : IEnseignantRepository
    {
        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EnseignantApiDto>>([
                new EnseignantApiDto(IdEnseignantPrincipal, "Issa", "Garba", Guid.NewGuid(), true, null, "M", null, null, null)]);
        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct) => throw new NotSupportedException();
    }

    /// <summary>Le calcul de la classe : Aminata seule, 15 en mathématiques (coef. 4) et 10 en français (coef. 3).</summary>
    private static ApercuBulletinClasse ApercuParDefaut(decimal? coefficientFrancais = 3m) => ConstructeurDocumentBulletinTests.Apercu(
        [new EleveCalcul(IdEleve, true, "F")],
        [("Mathématiques", 4m), ("Français", coefficientFrancais)],
        [(IdEleve, "Mathématiques", 15m), (IdEleve, "Français", 10m)]);

    private static BulletinViewModel CreerViewModel(
        FakeBulletinRepository bulletins, FakeEtablissementRepository? etablissement = null, ApercuBulletinClasse? apercu = null,
        IServiceDocumentsBulletin? documents = null)
    {
        ContexteBulletin.Prochain = (IdBulletin, IdEleve);
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", [CodesPermission.BulletinPublier]);
        var (eleves, classes, periodes, annees) = (new FakeEleveRepository(), new FakeClasseRepository(), new FakePeriodeNotationRepository(), new FakeAnneeScolaireRepository());
        var (affectations, enseignants) = (new FakeAffectationRepository(), new FakeEnseignantRepository());
        etablissement ??= new FakeEtablissementRepository();
        var calcul = new ApercuFixe(() => apercu ?? ApercuParDefaut());
        return new BulletinViewModel(
            bulletins, eleves, classes, periodes, annees, etablissement, affectations, enseignants, calcul,
            documents ?? new ServiceDocumentsBulletin(bulletins, eleves, classes, periodes, annees, etablissement, affectations, enseignants, calcul));
    }

    private static async Task AttendreAsync(BulletinViewModel vm)
    {
        for (var i = 0; i < 100 && vm.EstChargement; i++) await Task.Delay(10);
    }

    private static void Nettoyer()
    {
        SessionUtilisateur.Fermer();
        ContexteBulletin.Prochain = null;
    }

    [Fact]
    public async Task Charge_lidentite_reelle_et_la_page_calculee_par_le_moteur()
    {
        Nettoyer();
        try
        {
            var vm = CreerViewModel(new FakeBulletinRepository());
            Assert.Null(ContexteBulletin.Prochain);
            await AttendreAsync(vm);

            Assert.Null(vm.ErreurChargement);
            Assert.True(vm.AfficherDocument);
            Assert.Equal("Aminata Souleymane", vm.NomEleveAffiche);
            Assert.Equal("Bulletin de Aminata Souleymane", vm.TitrePage);

            var document = vm.Document!;
            Assert.Equal("SOULEYMANE Aminata", document.Identite.NomPrenom);
            Assert.Equal("NE-0107", document.Identite.Matricule);
            Assert.Equal("3ème A", document.Identite.Classe);
            Assert.Equal("M. Issa Garba", document.Identite.ProfesseurPrincipal);
            Assert.Equal("BULLETIN TRIMESTRIEL", document.Titre);
            Assert.Equal("Premier trimestre", document.SousTitre);
            Assert.Equal("LYCÉE MODERNE DE TEST", document.Entete.NomEcole);
            Assert.Equal("Niamey", document.Entete.LigneDetails);
            Assert.Equal("2026-2027", document.Entete.AnneeScolaire);

            // 15 × 4 = 60 et 10 × 3 = 30 : total 90 pour 7 coefficients, moyenne 12,86 ; seule de la classe : 1re.
            var maths = document.Tableau.Lignes.Single(l => l.Discipline == "Mathématiques");
            Assert.Equal(("4", "60,00"), (maths.Coefficient, maths.Moyenne));
            Assert.Equal("7", document.Tableau.TotalCoefficients);
            Assert.Equal("90,00", document.Tableau.TotalPoints);
            Assert.Equal("12,86", document.Identite.Moyenne);
            Assert.Equal(("1", "re"), (document.Identite.Rang.Nombre, document.Identite.Rang.Suffixe));
            Assert.Equal("Le Chef d'établissement", document.Signatures.Fonction);
            Assert.False(vm.EstPublie);
            Assert.Null(vm.AvertissementEcart);
        }
        finally { Nettoyer(); }
    }

    [Fact]
    public async Task Publier_appelle_le_service_et_recharge_le_bulletin()
    {
        Nettoyer();
        try
        {
            var bulletins = new FakeBulletinRepository();
            var vm = CreerViewModel(bulletins);
            await AttendreAsync(vm);

            var tache = vm.PublierCommand.ExecuteAsync(null);
            var modal = Assert.IsType<ConfirmationViewModel>(ServiceModal.Instance.ModalActif);
            await modal.ConfirmerCommand.ExecuteAsync(null);
            await tache;

            Assert.Equal(IdBulletin, bulletins.DernierBulletinPublie);
        }
        finally { Nettoyer(); }
    }

    /// <summary>Le titre et le nom du signataire sont ceux de Paramètres › Identité.</summary>
    [Fact]
    public async Task Le_signataire_est_celui_de_letablissement_reel()
    {
        Nettoyer();
        try
        {
            var etablissement = new FakeEtablissementRepository
            {
                Etablissement = new EtablissementApiDto(
                    Guid.NewGuid(), "EPP Aigle", SecteurApi.Prive, "Dosso", "Dosso", null, null, null,
                    "M. Issa Boubacar", "Le Directeur Général", null, 10m, 7, 50, false, false),
            };
            var vm = CreerViewModel(new FakeBulletinRepository(), etablissement);
            await AttendreAsync(vm);

            Assert.Equal("Le Directeur Général", vm.Document!.Signatures.Fonction);
            Assert.Equal("M. Issa Boubacar", vm.Document.Signatures.Nom);
            Assert.Equal("Fait à Dosso, le " + DateTime.Today.ToString("dd/MM/yyyy"), vm.Document.Pied.FaitA);
        }
        finally { Nettoyer(); }
    }

    /// <summary>La décision enregistrée (SyntheseBulletin.Decision) coche sa case dans « Observations ».</summary>
    [Fact]
    public async Task Une_decision_deja_renseignee_est_cochee()
    {
        Nettoyer();
        try
        {
            var vm = CreerViewModel(new FakeBulletinRepository(decision: "Passe"));
            await AttendreAsync(vm);

            Assert.True(vm.Document!.Blocs.Observations.Single(c => c.Libelle == "Passe").Cochee);
            Assert.False(vm.Document.Blocs.Observations.Single(c => c.Libelle == "Redouble").Cochee);
        }
        finally { Nettoyer(); }
    }

    /// <summary>Notes modifiées après la génération : la page montre le calcul à jour et le dit.</summary>
    [Fact]
    public async Task Un_ecart_avec_la_moyenne_enregistree_est_signale()
    {
        Nettoyer();
        try
        {
            var vm = CreerViewModel(new FakeBulletinRepository(moyenneEnregistree: 11.9m));
            await AttendreAsync(vm);

            Assert.NotNull(vm.AvertissementEcart);
            Assert.Contains("moyenne enregistrée : 11,90, recalculée : 12,86", vm.AvertissementEcart);
            Assert.True(vm.AfficherDocument);
        }
        finally { Nettoyer(); }
    }

    /// <summary>Un coefficient manquant n'est jamais remplacé par 1 : le bulletin n'est pas affiché, et le message dit quoi faire.</summary>
    [Fact]
    public async Task Un_coefficient_manquant_empeche_le_calcul_avec_un_message_clair()
    {
        Nettoyer();
        try
        {
            var vm = CreerViewModel(new FakeBulletinRepository(), apercu: ApercuParDefaut(coefficientFrancais: null));
            await AttendreAsync(vm);

            Assert.False(vm.AfficherDocument);
            Assert.Equal(
                "Le bulletin ne peut pas être calculé : le coefficient de « Français » n'est pas défini pour le niveau de cette classe. "
                + "Renseignez-le dans Paramètres › Matières (coefficients), puis rouvrez le bulletin.",
                vm.ErreurChargement);
        }
        finally { Nettoyer(); }
    }

    [AvaloniaFact]
    public void ConstructeurParameterless_resout_via_le_conteneur_sans_exception()
    {
        var vm = new BulletinViewModel();

        Assert.NotNull(vm);
    }

    /// <summary>Avec « Exporter », la barre d'actions ne tenait plus sur un téléphone (RAPPORT.md §117) : sous 760 px, les actions
    /// passent sous « Retour » et se replient au lieu de sortir de l'écran ; au-delà, elles restent à droite.</summary>
    [AvaloniaFact]
    public void La_barre_dactions_se_replie_sur_un_ecran_etroit()
    {
        Nettoyer();
        try
        {
            var vue = new Views.Documents.BulletinView();
            var fenetre = new Window { Width = 420, Height = 800, Content = vue };
            fenetre.Show();
            Dispatcher.UIThread.RunJobs();
            fenetre.UpdateLayout();

            var barre = vue.FindControl<Grid>("BarreActions")!;
            var actions = barre.Children.OfType<WrapPanel>().Single();
            Assert.Contains("etroit", barre.Classes);
            Assert.Equal(1, Grid.GetRow(actions));
            Assert.True(actions.Bounds.Right <= barre.Bounds.Width + 0.5, $"Actions hors de l'écran : {actions.Bounds.Right} > {barre.Bounds.Width}.");

            fenetre.Width = 1366;
            Dispatcher.UIThread.RunJobs();
            fenetre.UpdateLayout();
            Assert.DoesNotContain("etroit", barre.Classes);
            Assert.Equal(0, Grid.GetRow(actions));
            fenetre.Close();
        }
        finally { Nettoyer(); }
    }

    /// <summary>On n'exporte que ce qu'on voit (RAPPORT.md §117) : sans page affichée, « Exporter » ne propose rien.</summary>
    [Fact]
    public async Task Sans_page_affichee_rien_ne_sexporte()
    {
        Nettoyer();
        try
        {
            var vm = CreerViewModel(new FakeBulletinRepository(), apercu: ApercuParDefaut(coefficientFrancais: null));
            await AttendreAsync(vm);

            Assert.False(vm.PeutExporter);
            Assert.Null(vm.PreparerExportEleve(FormatExportBulletin.Pdf));
            Assert.Null(await vm.PreparerExportClasseAsync(FormatExportBulletin.Word));
            Assert.Null(vm.MessageErreurExport);
        }
        finally { Nettoyer(); }
    }

    private sealed class DocumentsEnPanne(Exception panne) : IServiceDocumentsBulletin
    {
        public Task<PagesBulletinsClasse> ConstruireClasseAsync(Guid classeId, Guid periodeId, CancellationToken ct) =>
            Task.FromException<PagesBulletinsClasse>(panne);
    }

    /// <summary>Un export de la classe impossible dit pourquoi, en clair, sans cacher la page de l'élève.</summary>
    [Fact]
    public async Task Un_export_de_classe_impossible_dit_pourquoi_sans_cacher_la_page()
    {
        Nettoyer();
        try
        {
            var raison = new ApercuBulletinImpossibleException("Aucun bulletin n'a encore été généré pour cette classe sur cette période.");
            var vm = CreerViewModel(new FakeBulletinRepository(), documents: new DocumentsEnPanne(raison));
            await AttendreAsync(vm);

            Assert.Null(await vm.PreparerExportClasseAsync(FormatExportBulletin.Pdf));
            Assert.Equal(raison.Message, vm.MessageErreurExport);

            var panneTechnique = CreerViewModel(new FakeBulletinRepository(),
                documents: new DocumentsEnPanne(new InvalidOperationException("SQLite Error 11: database disk image is malformed")));
            await AttendreAsync(panneTechnique);

            Assert.Null(await panneTechnique.PreparerExportClasseAsync(FormatExportBulletin.Pdf));
            Assert.StartsWith("Les bulletins de la classe n'ont pas pu être préparés.", panneTechnique.MessageErreurExport);
            Assert.DoesNotContain("SQLite", panneTechnique.MessageErreurExport);
            Assert.True(panneTechnique.AfficherDocument);
            Assert.False(panneTechnique.EstExportEnCours);
        }
        finally { Nettoyer(); }
    }
}
