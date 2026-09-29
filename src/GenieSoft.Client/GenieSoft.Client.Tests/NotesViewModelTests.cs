using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Notes;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre la réécriture du 2026-09-20 (recommandation UX/UI validée) :
/// NotesViewModel n'avait jusque-là aucun service Api — élèves/notes/classes
/// figés en dur. Ces tests portent surtout sur le calcul de moyenne pondérée
/// par coefficient d'évaluation (voir NoteEleveLigne), qui doit reproduire
/// EXACTEMENT la formule corrigée de GenererSynthesesPeriodeHandler côté
/// serveur (voir GenererSynthesesPeriodeHandlerTests.
/// Handle_pondere_la_moyenne_de_matiere_par_le_coefficient_de_chaque_evaluation).
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class NotesViewModelTests
{
    private static readonly Guid IdEtablissement = Guid.NewGuid();
    private static readonly Guid IdClasse = Guid.NewGuid();
    private static readonly Guid IdAnnee = Guid.NewGuid();
    private static readonly Guid IdMatiereMaths = Guid.NewGuid();
    private static readonly Guid IdMatiereFrancais = Guid.NewGuid();
    private static readonly Guid IdPeriode = Guid.NewGuid();
    private static readonly Guid IdEnseignant = Guid.NewGuid();
    private static readonly Guid IdEleve1 = Guid.NewGuid();
    private static readonly Guid IdEleve2 = Guid.NewGuid();
    private static readonly Guid IdEvalDevoir = Guid.NewGuid();
    private static readonly Guid IdEvalComposition = Guid.NewGuid();

    private sealed class FakeClasseRepository : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ClasseApiDto>>([new ClasseApiDto(IdClasse, "6ème A", Guid.NewGuid(), null, IdAnnee, 2, CycleApi.College, TypeEnseignementApi.General, null)]);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeMatiereRepository : IMatiereRepository
    {
        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<MatiereApiDto>>([
                new MatiereApiDto(IdMatiereMaths, "Mathématiques", "MATH"),
                new MatiereApiDto(IdMatiereFrancais, "Français", "FR"),
            ]);
        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakePeriodeNotationRepository : IPeriodeNotationRepository
    {
        public Task<IReadOnlyList<PeriodeNotationApiDto>> ObtenirPeriodesNotationAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<PeriodeNotationApiDto>>([new PeriodeNotationApiDto(IdPeriode, IdAnnee, "Trimestre 1", DateTime.Today.AddMonths(-1), DateTime.Today.AddMonths(2), false, true)]);
        public Task<Guid> CreerPeriodeNotationAsync(CreerPeriodeNotationApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierPeriodeNotationAsync(Guid periodeNotationId, ModifierPeriodeNotationApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverPeriodeNotationAsync(Guid periodeNotationId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeAffectationRepository : IAffectationEnseignantRepository
    {
        // Seule Mathématiques est affectée à cette classe : Français doit être
        // exclue de MatieresDisponibles une fois la classe sélectionnée.
        public Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AffectationEnseignantApiDto>>([
                new AffectationEnseignantApiDto(Guid.NewGuid(), IdEnseignant, IdClasse, IdMatiereMaths, IdAnnee, null, null, ProfesseurPrincipal: true),
            ]);
        public Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeInscriptionRepository : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<InscriptionApiDto>>([
                new InscriptionApiDto(Guid.NewGuid(), IdEleve1, IdAnnee, IdClasse, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
                new InscriptionApiDto(Guid.NewGuid(), IdEleve2, IdAnnee, IdClasse, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
            ]);
        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeEleveRepository : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EleveApiDto>>([
                new EleveApiDto(IdEleve1, "NE-0001", "Aminata", "Souleymane", Guid.NewGuid(), true),
                new EleveApiDto(IdEleve2, "NE-0002", "Boubacar", "Issa", Guid.NewGuid(), true),
            ]);
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeEvaluationRepository : IEvaluationRepository
    {
        public Task<IReadOnlyList<EvaluationApiDto>> ObtenirEvaluationsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EvaluationApiDto>>([
                new EvaluationApiDto(IdEvalDevoir, IdPeriode, IdClasse, IdMatiereMaths, IdEnseignant, Guid.NewGuid(), "Devoir", DateTime.Today.AddDays(-5), 20, 1m, StatutEvaluationApi.Brouillon),
                new EvaluationApiDto(IdEvalComposition, IdPeriode, IdClasse, IdMatiereMaths, IdEnseignant, Guid.NewGuid(), "Composition", DateTime.Today.AddDays(-1), 20, 2m, StatutEvaluationApi.Brouillon),
            ]);
        public Task<Guid> CreerEvaluationAsync(CreerEvaluationApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEvaluationAsync(Guid evaluationId, ModifierEvaluationApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task SoumettreEvaluationAsync(Guid evaluationId, CancellationToken ct) => Task.CompletedTask;
        public Task ValiderEvaluationAsync(Guid evaluationId, CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class FakeNoteRepository : INoteRepository
    {
        public List<NoteLotItemApiRequest> DernierLotEnregistre { get; } = [];

        public Task<IReadOnlyList<NoteApiDto>> ObtenirNotesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<NoteApiDto>>([
                new NoteApiDto(Guid.NewGuid(), IdEvalDevoir, IdEleve1, 10m, false),
                new NoteApiDto(Guid.NewGuid(), IdEvalComposition, IdEleve1, 16m, false),
            ]);

        public Task EnregistrerNotesLotAsync(IReadOnlyList<NoteLotItemApiRequest> notes, CancellationToken ct)
        {
            DernierLotEnregistre.Clear();
            DernierLotEnregistre.AddRange(notes);
            return Task.CompletedTask;
        }

        public Task<Guid> CreerNoteAsync(CreerNoteApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierNoteAsync(Guid id, ModifierNoteApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeTypeEvaluationRepository : ITypeEvaluationRepository
    {
        public Task<IReadOnlyList<TypeEvaluationApiDto>> ObtenirTypesEvaluationAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<TypeEvaluationApiDto>>([new TypeEvaluationApiDto(Guid.NewGuid(), "DEVOIR", "Devoir", true)]);
        public Task<Guid> CreerTypeEvaluationAsync(CreerTypeEvaluationApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierTypeEvaluationAsync(Guid typeEvaluationId, ModifierTypeEvaluationApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverTypeEvaluationAsync(Guid typeEvaluationId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeEnseignantRepository : IEnseignantRepository
    {
        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EnseignantApiDto>>([new EnseignantApiDto(IdEnseignant, "Halima", "Issoufou", Guid.NewGuid(), true, null, null, null, null, null)]);
        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeBulletinRepository : IBulletinRepository
    {
        public List<(Guid ClasseId, Guid PeriodeId)> AppelsGeneration { get; } = [];
        public IReadOnlyList<BulletinApiDto> Bulletins { get; set; } = [];

        public Task<IReadOnlyList<BulletinApiDto>> ObtenirBulletinsAsync(Guid? classeId, Guid? periodeId, Guid? eleveId, CancellationToken ct)
            => Task.FromResult(Bulletins);

        public Task GenererBulletinsAsync(Guid classeId, Guid periodeId, CancellationToken ct)
        {
            AppelsGeneration.Add((classeId, periodeId));
            return Task.CompletedTask;
        }

        public Task PublierBulletinAsync(Guid bulletinId, string? commentaireDirection, string? decision, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeSynthesePeriodeRepository : ISynthesePeriodeRepository
    {
        public List<(Guid ClasseId, Guid PeriodeId)> Appels { get; } = [];

        public Task GenererSynthesesAsync(Guid classeId, Guid periodeId, CancellationToken ct)
        {
            Appels.Add((classeId, periodeId));
            return Task.CompletedTask;
        }
    }

    private static (NotesViewModel vm, FakeNoteRepository notes, FakeBulletinRepository bulletins, FakeSynthesePeriodeRepository syntheses) CreerViewModelConnecte()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        var notes = new FakeNoteRepository();
        var bulletins = new FakeBulletinRepository();
        var syntheses = new FakeSynthesePeriodeRepository();
        var vm = new NotesViewModel(
            new FakeClasseRepository(), new FakeMatiereRepository(), new FakePeriodeNotationRepository(), new FakeAffectationRepository(),
            new FakeInscriptionRepository(), new FakeEleveRepository(), new FakeEvaluationRepository(), notes,
            new FakeTypeEvaluationRepository(), new FakeEnseignantRepository(), bulletins, syntheses);
        return (vm, notes, bulletins, syntheses);
    }

    private static async Task AttendreChargementReferentiels(NotesViewModel vm)
    {
        for (var i = 0; i < 50 && vm.EstChargementReferentiels; i++) await Task.Delay(10);
    }

    private static async Task AttendreChargementGrille(NotesViewModel vm)
    {
        for (var i = 0; i < 50 && vm.EstChargementGrille; i++) await Task.Delay(10);
    }

    [Fact]
    public async Task SelectionnerUneClasseFiltreLesMatieresParAffectationReelle()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var (vm, _, _, _) = CreerViewModelConnecte();
            await AttendreChargementReferentiels(vm);

            vm.ClasseSelectionnee = vm.ClassesDisponibles.Single();

            Assert.Single(vm.MatieresDisponibles);
            Assert.Equal("Mathématiques", vm.MatieresDisponibles[0].Nom);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task ChargeLaGrilleAvecLesColonnesReellesEtCalculeLaMoyennePondereeIdentiqueAuServeur()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var (vm, _, _, _) = CreerViewModelConnecte();
            await AttendreChargementReferentiels(vm);

            vm.ClasseSelectionnee = vm.ClassesDisponibles.Single();
            vm.MatiereSelectionnee = vm.MatieresDisponibles.Single();
            vm.PeriodeSelectionnee = vm.PeriodesDisponibles.Single();
            await AttendreChargementGrille(vm);

            Assert.Equal(2, vm.Colonnes.Count);
            Assert.Equal(2, vm.Lignes.Count);

            var ligneEleve1 = vm.Lignes.Single(l => l.EleveId == IdEleve1);
            // (10*1 + 16*2) / 3 = 14.00 — mêmes chiffres que
            // GenererSynthesesPeriodeHandlerTests.Handle_pondere_la_moyenne_de_matiere_par_le_coefficient_de_chaque_evaluation.
            Assert.Equal(14.00m, ligneEleve1.MoyenneValeur);

            var ligneEleve2 = vm.Lignes.Single(l => l.EleveId == IdEleve2);
            Assert.Null(ligneEleve2.MoyenneValeur);

            Assert.Equal("14,0 / 20", vm.MoyenneAffichee);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task EnregistrerLesNotesEnvoieUnLotExcluantLesCellulesVerrouillees()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var (vm, notes, _, _) = CreerViewModelConnecte();
            await AttendreChargementReferentiels(vm);
            vm.ClasseSelectionnee = vm.ClassesDisponibles.Single();
            vm.MatiereSelectionnee = vm.MatieresDisponibles.Single();
            vm.PeriodeSelectionnee = vm.PeriodesDisponibles.Single();
            await AttendreChargementGrille(vm);

            // Aucune évaluation n'est verrouillée dans ce fixture (toutes en
            // Brouillon) : les 2 élèves x 2 évaluations = 4 cellules attendues.
            await vm.EnregistrerNotesCommand.ExecuteAsync(null);

            Assert.Equal(4, notes.DernierLotEnregistre.Count);
            Assert.Contains(notes.DernierLotEnregistre, n => n.EvaluationId == IdEvalDevoir && n.EleveId == IdEleve1 && n.Valeur == 10m);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task GenererPourClasseOrchestreLesSynthesesPuisLesBulletins()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var (vm, _, bulletins, syntheses) = CreerViewModelConnecte();
            await AttendreChargementReferentiels(vm);
            vm.PeriodeSelectionnee = vm.PeriodesDisponibles.Single();
            for (var i = 0; i < 50 && vm.LignesBulletins.Count == 0; i++) await Task.Delay(10);

            var ligneClasse = new ClasseBulletinLigne(IdClasse, "6ème A", 2, 0, "—", "Non généré");
            await vm.GenererPourClasseCommand.ExecuteAsync(ligneClasse);

            Assert.Single(syntheses.Appels);
            Assert.Equal((IdClasse, IdPeriode), syntheses.Appels[0]);
            Assert.Single(bulletins.AppelsGeneration);
            Assert.Equal((IdClasse, IdPeriode), bulletins.AppelsGeneration[0]);
        }
        finally { SessionUtilisateur.Fermer(); }
    }
}
