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
public class PortailEleveViewModelTests
{
    private static readonly Guid EleveId = Guid.NewGuid();
    private static readonly Guid AnneeScolaireId = Guid.NewGuid();
    private static readonly Guid ClasseId = Guid.NewGuid();
    private static readonly Guid EvaluationId = Guid.NewGuid();
    private static readonly Guid MatiereId = Guid.NewGuid();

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

    private static PortailEleveViewModel CreerViewModel(
        EleveLigne eleve,
        IReadOnlyList<InscriptionApiDto>? inscriptions = null, IReadOnlyList<ClasseApiDto>? classes = null,
        IReadOnlyList<NoteApiDto>? notes = null, IReadOnlyList<EvaluationApiDto>? evaluations = null,
        IReadOnlyList<MatiereApiDto>? matieres = null, IReadOnlyList<PresenceApiDto>? presences = null)
    {
        ContextePortailEleve.Prochain = eleve;
        return new PortailEleveViewModel(
            new FaussesInscriptions(inscriptions ?? []), new FaussesClasses(classes ?? []),
            new FaussesNotes(notes ?? []), new FaussesEvaluations(evaluations ?? []),
            new FaussesMatieres(matieres ?? []), new FaussesPresences(presences ?? []));
    }

    private static async Task AttendreChargementAsync(PortailEleveViewModel vm)
    {
        for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);
    }

    [Fact]
    public async Task ConsommeLeContexteEtChargeClasseNotesEtAlertePresences()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var eleveOrigine = new EleveLigne(EleveId, "Aminata", "Souleymane", "NE-LSA-2026-0107", true);
            var inscriptions = new[] { new InscriptionApiDto(Guid.NewGuid(), EleveId, AnneeScolaireId, ClasseId, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive) };
            var classes = new[] { new ClasseApiDto(ClasseId, "3ème A", Guid.NewGuid(), null, AnneeScolaireId, 40, CycleApi.College, TypeEnseignementApi.General, "Salle 7") };
            var evaluations = new[] { new EvaluationApiDto(EvaluationId, Guid.NewGuid(), ClasseId, MatiereId, Guid.NewGuid(), Guid.NewGuid(), "Devoir 1", DateTime.Today, 20, 4, StatutEvaluationApi.Validee) };
            var matieres = new[] { new MatiereApiDto(MatiereId, "Mathématiques", null) };
            var notes = new[] { new NoteApiDto(Guid.NewGuid(), EvaluationId, EleveId, 14, false) };
            var presences = new[]
            {
                new PresenceApiDto(Guid.NewGuid(), EleveId, ClasseId, DateTime.Today, StatutPresenceApi.Absent, null, StatutJustificationApi.EnAttente, null),
            };

            var vm = CreerViewModel(eleveOrigine, inscriptions, classes, notes, evaluations, matieres, presences);
            await AttendreChargementAsync(vm);

            Assert.Null(ContextePortailEleve.Prochain);
            Assert.Equal("Aminata Souleymane", vm.NomAffiche);
            Assert.Equal("3ème A", vm.ClasseAffichee);
            var ligne = Assert.Single(vm.Notes);
            Assert.Equal("Mathématiques", ligne.Matiere);
            Assert.Equal(1, vm.AbsencesEnAttenteCount);
            Assert.Equal("1 absence en attente de justification", vm.AlertePresencesTexte);
            Assert.True(vm.AAlertePresences);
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

        var vm = new PortailEleveViewModel(
            new FaussesInscriptions([]), new FaussesClasses([]), new FaussesNotes([]),
            new FaussesEvaluations([]), new FaussesMatieres([]), new FaussesPresences([]));
        await AttendreChargementAsync(vm);

        Assert.Equal("Aminata Souleymane", vm.NomAffiche);
        Assert.Equal("—", vm.ClasseAffichee);
        Assert.Empty(vm.Notes);
        Assert.Equal(0, vm.AbsencesEnAttenteCount);
        Assert.False(vm.AAlertePresences);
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

            // Même référence transmise, jamais reconstruite (leçon C2) :
            // preuve que Prenom/DateNaissance/Sexe/Actif ne sont pas perdus.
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
            var vm = new PortailEleveViewModel(
                new FaussesInscriptions([]), new FaussesClasses([]), new FaussesNotes([]),
                new FaussesEvaluations([]), new FaussesMatieres([]), new FaussesPresences([]));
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

    // ---------- Raccourcis « Emploi du temps complet » / « Semaine complète » (inertes jusqu'au 2026-10-27) ----------

    [Fact]
    public async Task Les_raccourcis_emploi_du_temps_ouvrent_celui_de_la_classe_de_l_eleve()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var eleve = new EleveLigne(EleveId, "Aminata", "Souleymane", "NE-LSA-2026-0107", true);
            var inscriptions = new[] { new InscriptionApiDto(Guid.NewGuid(), EleveId, AnneeScolaireId, ClasseId, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive) };
            var classes = new[] { new ClasseApiDto(ClasseId, "3ème A", Guid.NewGuid(), null, AnneeScolaireId, 40, CycleApi.College, TypeEnseignementApi.General, "Salle 7") };
            var vm = CreerViewModel(eleve, inscriptions, classes);
            await AttendreChargementAsync(vm);
            string? destination = null;
            vm.NavigationDemandee += (_, cible) => destination = cible;

            Assert.True(vm.VoirEmploiDuTempsCommand.CanExecute(null));
            vm.VoirEmploiDuTempsCommand.Execute(null);

            Assert.Equal("classes-emploi-du-temps", destination);
            Assert.Equal((ClasseId, "3ème A"), ContexteEmploiDuTempsClasse.Prochain);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContextePortailEleve.Prochain = null;
            ContexteEmploiDuTempsClasse.Prochain = null;
        }
    }

    [Fact]
    public async Task Sans_classe_connue_les_raccourcis_emploi_du_temps_restent_desactives()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = CreerViewModel(new EleveLigne(EleveId, "Aminata", "Souleymane", "NE-LSA-2026-0107", true));
            await AttendreChargementAsync(vm);

            Assert.False(vm.VoirEmploiDuTempsCommand.CanExecute(null));
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContextePortailEleve.Prochain = null;
        }
    }
}
