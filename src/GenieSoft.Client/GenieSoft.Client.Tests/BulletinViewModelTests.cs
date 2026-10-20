using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Documents;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre la réécriture du 2026-09-20 (recommandation UX/UI validée) :
/// BulletinViewModel affichait jusque-là "Aminata Souleymane" figée, quel
/// que soit l'élève. L'identité vient désormais de ContexteBulletin.Prochain
/// et toutes les valeurs de GET /api/bulletins?eleveId= — "Points" (Note ×
/// Coefficient) et la ligne "Total" sont calculés à l'affichage, jamais
/// stockés côté serveur.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class BulletinViewModelTests
{
    private static readonly Guid IdBulletin = Guid.NewGuid();
    private static readonly Guid IdEleve = Guid.NewGuid();
    private static readonly Guid IdClasse = Guid.NewGuid();
    private static readonly Guid IdPeriode = Guid.NewGuid();
    private static readonly Guid IdAnnee = Guid.NewGuid();

    /// <summary>gabaritBulletinId/decision (Point 2 de l'audit, lot 1) — configurables pour les
    /// tests dédiés au rendu piloté par gabarit et à l'affichage de la décision ; null par
    /// défaut, comportement inchangé pour tous les tests pré-existants.</summary>
    private sealed class FakeBulletinRepository(Guid? gabaritBulletinId = null, string? decision = null) : IBulletinRepository
    {
        public Guid? DernierBulletinPublie { get; private set; }

        public Task<IReadOnlyList<BulletinApiDto>> ObtenirBulletinsAsync(Guid? classeId, Guid? periodeId, Guid? eleveId, CancellationToken ct)
            => Task.FromResult<IReadOnlyList<BulletinApiDto>>([
                new BulletinApiDto(IdBulletin, Guid.NewGuid(), IdPeriode, IdEleve, IdClasse, 1, StatutBulletinApi.Genere,
                    [
                        new LigneBulletinApiDto(Guid.NewGuid(), Guid.NewGuid(), "Mathématiques", 4m, "Halima Issoufou", 15m, 12.5m, 1, "Encouragements"),
                        new LigneBulletinApiDto(Guid.NewGuid(), Guid.NewGuid(), "Français", 3m, null, 10m, 11m, 5, "Passable"),
                    ],
                    new SyntheseBulletinApiDto(Guid.NewGuid(), 12.86m, 11.9m, 3, 40, null, decision),
                    gabaritBulletinId)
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
            => Task.FromResult<IReadOnlyList<EleveApiDto>>([new EleveApiDto(IdEleve, "NE-0107", "Aminata", "Souleymane", Guid.NewGuid(), true)]);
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

    /// <summary>Point 2 de l'audit (lot 1, rendu piloté par gabarit) — liste configurable par
    /// test ; vide par défaut (un bulletin sans GabaritBulletinId n'en a de toute façon besoin
    /// d'aucun, voir SchemaMisePageBulletin.ParDefaut).</summary>
    private sealed class FakeGabaritBulletinRepository : IGabaritBulletinRepository
    {
        public List<GabaritBulletinApiDto> Gabarits { get; set; } = [];
        public Task<IReadOnlyList<GabaritBulletinApiDto>> ObtenirGabaritsBulletinAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<GabaritBulletinApiDto>>(Gabarits);
    }

    /// <summary>Point 2 de l'audit (lot 1) — établissement par défaut proche d'une installation
    /// réelle minimale (nom/ville renseignés, signataire non renseigné : couvre le repli "La
    /// Direction" générique).</summary>
    private sealed class FakeEtablissementRepository : IEtablissementRepository
    {
        public EtablissementApiDto Etablissement { get; set; } = new(
            Guid.NewGuid(), "Lycée Moderne de Test", SecteurApi.Public, "Niamey", "Niamey", null, null, null, null, null, null,
            10m, 7, 50, false, false);
        public Task<EtablissementApiDto> ObtenirEtablissementAsync(CancellationToken ct) => Task.FromResult(Etablissement);
        public Task ModifierIdentiteAsync(ModifierIdentiteEtablissementApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierParametresAcademiquesAsync(ModifierParametresAcademiquesEtablissementApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private static BulletinViewModel CreerViewModel(
        FakeBulletinRepository bulletins, FakeGabaritBulletinRepository? gabarits = null, FakeEtablissementRepository? etablissement = null)
    {
        ContexteBulletin.Prochain = (IdBulletin, IdEleve);
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        return new BulletinViewModel(
            bulletins, new FakeEleveRepository(), new FakeClasseRepository(), new FakePeriodeNotationRepository(), new FakeAnneeScolaireRepository(),
            gabarits ?? new FakeGabaritBulletinRepository(), etablissement ?? new FakeEtablissementRepository());
    }

    [Fact]
    public async Task ChargeLidentiteReelleEtCalculeLesPointsEtLeTotal()
    {
        SessionUtilisateur.Fermer();
        ContexteBulletin.Prochain = null;
        try
        {
            var bulletins = new FakeBulletinRepository();
            var vm = CreerViewModel(bulletins);

            Assert.Null(ContexteBulletin.Prochain);
            for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);

            Assert.Equal("Aminata Souleymane", vm.NomEleveAffiche);
            Assert.Equal("NE-0107", vm.MatriculeAffiche);
            Assert.Equal("3ème A", vm.ClasseAffichee);

            Assert.Equal(2, vm.Lignes.Count);
            var ligneMaths = vm.Lignes[0];
            Assert.Equal("Mathématiques", ligneMaths.Matiere);
            Assert.Equal("4", ligneMaths.Coefficient);
            // 15 (note) x 4 (coefficient) = 60.
            Assert.Equal("60,00", ligneMaths.Points);
            Assert.Equal("Encouragements", ligneMaths.Appreciation);
            // Point 2 de l'audit : MoyenneClasse/RangMatiere sont déjà calculées côté serveur —
            // ce test couvre qu'elles atteignent bien le ViewModel, pas seulement le DTO.
            Assert.Equal("12,50", ligneMaths.MoyenneClasse);
            Assert.Equal("1e", ligneMaths.RangMatiere);

            // Total coefficients = 4 + 3 = 7 ; total points = 60 + (10*3=30) = 90.
            Assert.Equal("7,00", vm.TotalCoefficientAffiche);
            Assert.Equal("90,00", vm.TotalPointsAffiche);

            Assert.Equal("12,86 / 20", vm.MoyenneGeneraleAffichee);
            Assert.Equal("3e / 40", vm.RangAffiche);
            // Mention globale dérivée de MoyenneGenerale (12,86 -> "Satisfaisant"),
            // pas de l'appréciation d'une matière en particulier.
            Assert.Equal("Satisfaisant", vm.MentionAffichee);
            Assert.False(vm.EstPublie);

            // Point 2 de l'audit : lettre d'en-tête réelle (remplace le placeholder fixe
            // "Complexe Scolaire Le Sahel"), et toutes les colonnes affichées par défaut
            // (bulletin sans GabaritBulletinId -> SchemaMisePageBulletin.ParDefaut).
            Assert.Equal("Lycée Moderne de Test", vm.NomEtablissementAffiche);
            Assert.Equal("Niamey · Niamey", vm.AdresseEtablissementAffichee);
            Assert.Equal("La Direction", vm.FonctionSignataireAffichee);
            Assert.True(vm.AfficherMoyenneClasseParMatiere);
            Assert.True(vm.AfficherRangParMatiere);
            Assert.True(vm.AfficherRangGlobal);
            Assert.Null(vm.DecisionAffichee);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteBulletin.Prochain = null;
        }
    }

    [Fact]
    public async Task PublierAppelleLeServiceEtRechargeLeBulletin()
    {
        SessionUtilisateur.Fermer();
        ContexteBulletin.Prochain = null;
        try
        {
            var bulletins = new FakeBulletinRepository();
            var vm = CreerViewModel(bulletins);
            for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);

            var tache = vm.PublierCommand.ExecuteAsync(null);
            var modal = Assert.IsType<ConfirmationViewModel>(ServiceModal.Instance.ModalActif);
            await modal.ConfirmerCommand.ExecuteAsync(null);
            await tache;

            Assert.Equal(IdBulletin, bulletins.DernierBulletinPublie);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteBulletin.Prochain = null;
        }
    }

    /// <summary>Point 2 de l'audit (lot 1, rendu piloté par gabarit) — le gabarit système
    /// "Professionnel (sans rang)" masque la moyenne de classe/le rang par matière ET le rang
    /// global, sans que les données sous-jacentes (toujours calculées par
    /// GenererBulletinsHandler) ne changent.</summary>
    [Fact]
    public async Task UnGabaritSansRangMasqueLesColonnesDeMoyenneDeClasseEtDeRang()
    {
        SessionUtilisateur.Fermer();
        ContexteBulletin.Prochain = null;
        try
        {
            var idGabarit = Guid.NewGuid();
            var bulletins = new FakeBulletinRepository(idGabarit);
            var gabarits = new FakeGabaritBulletinRepository
            {
                Gabarits = [new GabaritBulletinApiDto(
                    idGabarit, "Professionnel (sans rang)", null, null,
                    """{"AfficherMoyenneClasseParMatiere":false,"AfficherRangParMatiere":false,"AfficherRangGlobal":false}""",
                    false, true, null, false)],
            };
            var vm = CreerViewModel(bulletins, gabarits);
            for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);

            Assert.False(vm.AfficherMoyenneClasseParMatiere);
            Assert.False(vm.AfficherRangParMatiere);
            Assert.False(vm.AfficherRangGlobal);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteBulletin.Prochain = null;
        }
    }

    /// <summary>Point 2 de l'audit — le titre du signataire (ex. "Le Directeur Général") et son
    /// nom sont ceux réellement configurés dans Paramètres > Identité, pas un libellé générique
    /// ni un gabarit : c'est la même personne qui signe quel que soit le gabarit de rendu.</summary>
    [Fact]
    public async Task LeSignataireAffermeEstCeluiDeLetablissementReel()
    {
        SessionUtilisateur.Fermer();
        ContexteBulletin.Prochain = null;
        try
        {
            var bulletins = new FakeBulletinRepository();
            var etablissement = new FakeEtablissementRepository
            {
                Etablissement = new EtablissementApiDto(
                    Guid.NewGuid(), "EPP Aigle", SecteurApi.Prive, "Dosso", "Dosso", null, null, null,
                    "M. Issa Boubacar", "Le Directeur Général", null, 10m, 7, 50, false, false),
            };
            var vm = CreerViewModel(bulletins, etablissement: etablissement);
            for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);

            Assert.Equal("Le Directeur Général", vm.FonctionSignataireAffichee);
            Assert.Equal("M. Issa Boubacar", vm.NomSignataireAffiche);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteBulletin.Prochain = null;
        }
    }

    /// <summary>Point 2 de l'audit — SyntheseBulletin.Decision existe et est tracée dès la
    /// publication (PublierBulletinHandler), mais n'était jusqu'ici jamais affichée.</summary>
    [Fact]
    public async Task UneDecisionDejaRenseigneeEstAffichee()
    {
        SessionUtilisateur.Fermer();
        ContexteBulletin.Prochain = null;
        try
        {
            var vm = CreerViewModel(new FakeBulletinRepository(decision: "Admis"));
            for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);

            Assert.Equal("Admis", vm.DecisionAffichee);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteBulletin.Prochain = null;
        }
    }

    [AvaloniaFact]
    public void ConstructeurParameterless_resout_via_le_conteneur_sans_exception()
    {
        var vm = new BulletinViewModel();

        Assert.NotNull(vm);
    }
}
