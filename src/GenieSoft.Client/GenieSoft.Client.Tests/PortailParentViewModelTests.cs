using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using GenieSoft.Client.ViewModels.Portails;
using Xunit;

namespace GenieSoft.Client.Tests;

[Collection("État applicatif statique séquentiel")]
public class PortailParentViewModelTests
{
    private static readonly Guid EleveId = Guid.NewGuid();
    private static readonly Guid AnneeScolaireId = Guid.NewGuid();
    private static readonly Guid ClasseId = Guid.NewGuid();
    private static readonly Guid EvaluationId = Guid.NewGuid();
    private static readonly Guid MatiereId = Guid.NewGuid();
    private static readonly Guid EcheancierId = Guid.NewGuid();
    private static readonly Guid TuteurId = Guid.NewGuid();

    private sealed class FaussesInscriptions(IReadOnlyList<InscriptionApiDto> valeurs) : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FaussesClasses(IReadOnlyList<ClasseApiDto> valeurs) : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FaussesNotes(IReadOnlyList<NoteApiDto> valeurs) : INoteRepository
    {
        public Task<IReadOnlyList<NoteApiDto>> ObtenirNotesAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerNoteAsync(CreerNoteApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierNoteAsync(Guid id, ModifierNoteApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task EnregistrerNotesLotAsync(IReadOnlyList<NoteLotItemApiRequest> notes, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FaussesEvaluations(IReadOnlyList<EvaluationApiDto> valeurs) : IEvaluationRepository
    {
        public Task<IReadOnlyList<EvaluationApiDto>> ObtenirEvaluationsAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerEvaluationAsync(CreerEvaluationApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierEvaluationAsync(Guid evaluationId, ModifierEvaluationApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task SoumettreEvaluationAsync(Guid evaluationId, CancellationToken ct) => throw new NotImplementedException();
        public Task ValiderEvaluationAsync(Guid evaluationId, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FaussesMatieres(IReadOnlyList<MatiereApiDto> valeurs) : IMatiereRepository
    {
        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotImplementedException();
        public Task ReactiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FaussesPresences(IReadOnlyList<PresenceApiDto> valeurs) : IPresenceRepository
    {
        public Task<IReadOnlyList<PresenceApiDto>> ObtenirPresencesAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerPresenceAsync(CreerPresenceApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierPresenceAsync(Guid id, ModifierPresenceApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task JustifierAsync(Guid id, JustifierPresenceApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task<IReadOnlyList<HistoriquePresenceApiDto>> ObtenirHistoriqueAsync(Guid presenceId, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FauxEcheanciers(IReadOnlyList<EcheancierApiDto> valeurs) : IEcheancierRepository
    {
        public Task<IReadOnlyList<EcheancierApiDto>> ObtenirEcheanciersAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerEcheancierAsync(CreerEcheancierApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task<IReadOnlyList<Guid>> CreerEcheanciersAsync(CreerEcheanciersApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierEcheancierAsync(Guid id, ModifierEcheancierApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task<IReadOnlyList<AssignationEleveApiDto>> ObtenirAssignationsParEleveAsync(CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FauxPaiements(IReadOnlyList<PaiementApiDto> valeurs) : IPaiementRepository
    {
        public Task<IReadOnlyList<PaiementApiDto>> ObtenirPaiementsAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerPaiementAsync(CreerPaiementApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task<IReadOnlyList<Guid>> CreerPaiementsAsync(CreerPaiementsApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FauxTuteurs(IReadOnlyList<TuteurApiDto> valeurs) : ITuteurRepository
    {
        public Task<IReadOnlyList<TuteurApiDto>> ObtenirTuteursAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerTuteurAsync(CreerTuteurApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FauxElevesTuteurs(IReadOnlyList<EleveTuteurApiDto> valeurs) : IEleveTuteurRepository
    {
        public Task<IReadOnlyList<EleveTuteurApiDto>> ObtenirElevesTuteursAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerEleveTuteurAsync(CreerEleveTuteurApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
    }

    private static PortailParentViewModel CreerViewModel(
        EleveLigne eleve,
        IReadOnlyList<InscriptionApiDto>? inscriptions = null, IReadOnlyList<ClasseApiDto>? classes = null,
        IReadOnlyList<NoteApiDto>? notes = null, IReadOnlyList<EvaluationApiDto>? evaluations = null,
        IReadOnlyList<MatiereApiDto>? matieres = null, IReadOnlyList<PresenceApiDto>? presences = null,
        IReadOnlyList<EcheancierApiDto>? echeanciers = null, IReadOnlyList<PaiementApiDto>? paiements = null,
        IReadOnlyList<TuteurApiDto>? tuteurs = null, IReadOnlyList<EleveTuteurApiDto>? elevesTuteurs = null)
    {
        ContextePortailEleve.Prochain = eleve;
        return new PortailParentViewModel(
            new FaussesInscriptions(inscriptions ?? []), new FaussesClasses(classes ?? []),
            new FaussesNotes(notes ?? []), new FaussesEvaluations(evaluations ?? []),
            new FaussesMatieres(matieres ?? []), new FaussesPresences(presences ?? []),
            new FauxEcheanciers(echeanciers ?? []), new FauxPaiements(paiements ?? []),
            new FauxTuteurs(tuteurs ?? []), new FauxElevesTuteurs(elevesTuteurs ?? []));
    }

    private static async Task AttendreChargementAsync(PortailParentViewModel vm)
    {
        for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);
    }

    [Fact]
    public async Task ChargeVersementsEtTuteurEnPlusDeLaClasseEtDesNotes()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var eleveOrigine = new EleveLigne(EleveId, "Aminata", "Souleymane", "NE-LSA-2026-0107", true);
            var inscriptions = new[] { new InscriptionApiDto(Guid.NewGuid(), EleveId, AnneeScolaireId, ClasseId, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive) };
            var classes = new[] { new ClasseApiDto(ClasseId, "3ème A", Guid.NewGuid(), null, AnneeScolaireId, 40, CycleApi.College, TypeEnseignementApi.General, "Salle 7") };
            var echeanciers = new[] { new EcheancierApiDto(EcheancierId, EleveId, Guid.NewGuid(), Guid.NewGuid(), 60_000m, new DateTime(2026, 12, 15), 0m, 60_000m, StatutEcheancierApi.Actif) };
            var liens = new[] { new EleveTuteurApiDto(Guid.NewGuid(), EleveId, TuteurId, true, 1) };
            var tuteurs = new[] { new TuteurApiDto(TuteurId, "Ibrahim", "Souleymane", "Père", "90000000", null, true) };

            var vm = CreerViewModel(eleveOrigine, inscriptions, classes, echeanciers: echeanciers, tuteurs: tuteurs, elevesTuteurs: liens);
            await AttendreChargementAsync(vm);

            Assert.Equal("3ème A", vm.ClasseAffichee);
            var versement = Assert.Single(vm.Versements);
            Assert.True(versement.AVenir);
            Assert.Equal("Tuteur : Ibrahim Souleymane", vm.TuteurAffiche);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContextePortailEleve.Prochain = null;
        }
    }

    [Fact]
    public async Task RetombeSurLEleveDeDemonstrationSiAucunContexte()
    {
        ContextePortailEleve.Prochain = null;

        var vm = new PortailParentViewModel(
            new FaussesInscriptions([]), new FaussesClasses([]), new FaussesNotes([]),
            new FaussesEvaluations([]), new FaussesMatieres([]), new FaussesPresences([]),
            new FauxEcheanciers([]), new FauxPaiements([]), new FauxTuteurs([]), new FauxElevesTuteurs([]));
        await AttendreChargementAsync(vm);

        Assert.Equal("Aminata Souleymane", vm.NomAffiche);
        Assert.Empty(vm.Versements);
        Assert.Equal("—", vm.TuteurAffiche);
    }

    [Fact]
    public async Task RetourFichePoseLObjetEleveLigneOrigineSansLeReconstruireEtDemandeLaNavigation()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var eleveOrigine = new EleveLigne(EleveId, "Aminata", "Souleymane", "NE-LSA-2026-0107", true);
            var vm = CreerViewModel(eleveOrigine);
            await AttendreChargementAsync(vm);
            string? ecranDemande = null;
            vm.NavigationDemandee += (_, ecran) => ecranDemande = ecran;

            vm.RetourFicheCommand.Execute(null);

            Assert.Same(eleveOrigine, ContexteFicheEleve.Prochain);
            Assert.Equal("eleves-fiche", ecranDemande);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteFicheEleve.Prochain = null;
            ContextePortailEleve.Prochain = null;
        }
    }

    [Fact]
    public async Task RetourFicheNeTransmetPasLEleveDeDemonstrationSansContexteReel()
    {
        try
        {
            ContextePortailEleve.Prochain = null;
            var vm = new PortailParentViewModel(
                new FaussesInscriptions([]), new FaussesClasses([]), new FaussesNotes([]),
                new FaussesEvaluations([]), new FaussesMatieres([]), new FaussesPresences([]),
                new FauxEcheanciers([]), new FauxPaiements([]), new FauxTuteurs([]), new FauxElevesTuteurs([]));
            await AttendreChargementAsync(vm);
            string? ecranDemande = null;
            vm.NavigationDemandee += (_, ecran) => ecranDemande = ecran;

            vm.RetourFicheCommand.Execute(null);

            // Repli de démonstration (aucun contexte réel) : ne doit jamais
            // être retransmis à la Fiche Élève (défaut I1 de la revue finale).
            Assert.Null(ContexteFicheEleve.Prochain);
            Assert.Equal("eleves-fiche", ecranDemande);
        }
        finally
        {
            ContexteFicheEleve.Prochain = null;
            ContextePortailEleve.Prochain = null;
        }
    }
}
