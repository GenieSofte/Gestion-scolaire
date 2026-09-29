using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Statistiques;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre la réécriture du 2026-09-20 (recommandation UX/UI validée) :
/// StatistiquesViewModel calcule désormais tout en direct depuis les
/// données réelles (Élèves/Classes/Inscriptions/Sessions d'examens) au lieu
/// des valeurs codées en dur de la première transcription.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class StatistiquesViewModelTests
{
    private static readonly Guid IdAnnee = Guid.NewGuid();
    private static readonly Guid IdClasse6A = Guid.NewGuid();
    private static readonly Guid IdClasseTerm = Guid.NewGuid();
    private static readonly Guid IdEleve1 = Guid.NewGuid();
    private static readonly Guid IdEleve2 = Guid.NewGuid();
    private static readonly Guid IdEleve3 = Guid.NewGuid();

    private static readonly AnneeScolaireApiDto Annee = new(IdAnnee, "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 1));
    private static readonly ClasseApiDto Classe6A = new(IdClasse6A, "6ème A", Guid.NewGuid(), null, IdAnnee, 40, CycleApi.College, TypeEnseignementApi.General, null);
    private static readonly ClasseApiDto ClasseTerm = new(IdClasseTerm, "Terminale A", Guid.NewGuid(), null, IdAnnee, 30, CycleApi.Lycee, TypeEnseignementApi.General, null);

    // Naissances décalées d'un mois supplémentaire pour ne jamais tomber sur
    // la limite exacte de l'anniversaire du jour du test.
    private static readonly EleveApiDto Eleve1 = new(IdEleve1, "NE-0001", "Aïcha", "Moussa", Guid.NewGuid(), true, "Féminin", DateTime.Today.AddYears(-12).AddMonths(-1));
    private static readonly EleveApiDto Eleve2 = new(IdEleve2, "NE-0002", "Boubacar", "Issa", Guid.NewGuid(), true, "Masculin", DateTime.Today.AddYears(-17).AddMonths(-1));
    private static readonly EleveApiDto Eleve3 = new(IdEleve3, "NE-0003", "Rakia", "Halidou", Guid.NewGuid(), true, null, DateTime.Today.AddYears(-12).AddMonths(-1));

    private sealed class FakeEleveRepository : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EleveApiDto>>([Eleve1, Eleve2, Eleve3]);
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeClasseRepository : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<ClasseApiDto>>([Classe6A, ClasseTerm]);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeInscriptionRepository : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<InscriptionApiDto>>(
        [
            new(Guid.NewGuid(), IdEleve1, IdAnnee, IdClasse6A, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
            new(Guid.NewGuid(), IdEleve2, IdAnnee, IdClasseTerm, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
            new(Guid.NewGuid(), IdEleve3, IdAnnee, IdClasse6A, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
        ]);
        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeAnneeScolaireRepository : IAnneeScolaireRepository
    {
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>([Annee]);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeSessionExamenRepository(IReadOnlyList<SessionExamenApiDto> sessions, IReadOnlyDictionary<Guid, IReadOnlyList<CandidatExamenApiDto>> candidats) : ISessionExamenRepository
    {
        public Task<IReadOnlyList<SessionExamenApiDto>> ObtenirSessionsExamenAsync(CancellationToken ct) => Task.FromResult(sessions);
        public Task<IReadOnlyList<CandidatExamenApiDto>> ObtenirCandidatsAsync(Guid sessionId, CancellationToken ct) => Task.FromResult(candidats[sessionId]);
        public Task<Guid> CreerSessionExamenAsync(CreerSessionExamenApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ExporterListeCandidatsAsync(Guid sessionId, CancellationToken ct) => throw new NotSupportedException();
        public Task MarquerCandidatsConvoquesAsync(Guid sessionId, CancellationToken ct) => throw new NotSupportedException();
        public Task EnregistrerResultatCandidatAsync(Guid sessionId, Guid candidatId, ResultatExamenApi resultat, CancellationToken ct) => throw new NotSupportedException();
    }

    private static StatistiquesViewModel CreerViewModel(
        IReadOnlyList<SessionExamenApiDto>? sessions = null, IReadOnlyDictionary<Guid, IReadOnlyList<CandidatExamenApiDto>>? candidats = null)
        => new(
            new FakeEleveRepository(), new FakeClasseRepository(), new FakeInscriptionRepository(), new FakeAnneeScolaireRepository(),
            new FakeSessionExamenRepository(sessions ?? [], candidats ?? new Dictionary<Guid, IReadOnlyList<CandidatExamenApiDto>>()));

    private static async Task AttendreChargementAsync(StatistiquesViewModel vm)
    {
        for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);
        // Laisse le second passage asynchrone (résultats d'examens) se terminer.
        await Task.Delay(20);
    }

    [Fact]
    public async Task Chargement_calcule_effectif_et_classes_reels()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = CreerViewModel();
            await AttendreChargementAsync(vm);

            Assert.Null(vm.ErreurChargement);
            Assert.Equal("3", vm.TexteEffectifTotal);
            Assert.Equal("2", vm.TexteNombreClasses);
            Assert.Equal("1 Collège · 1 Lycée", vm.TexteNombreClassesDelta);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Repartition_sexe_ignore_les_eleves_sans_sexe_renseigne()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = CreerViewModel();
            await AttendreChargementAsync(vm);

            Assert.True(vm.RepartitionSexeDisponible);
            Assert.Equal("50 % · 50 %", vm.TexteRepartitionSexe);
            Assert.Equal("1 fille(s) · 1 garçon(s)", vm.TexteRepartitionSexeDetail);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Filtre_cycle_recalcule_effectif_et_classes()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = CreerViewModel();
            await AttendreChargementAsync(vm);

            vm.CycleSelectionne = vm.Cycles.Single(c => c.Valeur == CycleApi.College);

            Assert.Equal("2", vm.TexteEffectifTotal);
            Assert.Equal("1", vm.TexteNombreClasses);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Effectif_par_age_groupe_par_tranche_reelle()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = CreerViewModel();
            await AttendreChargementAsync(vm);

            var tranche1113 = vm.EffectifParAge.Single(l => l.Libelle == "11–13 ans");
            var tranche1719 = vm.EffectifParAge.Single(l => l.Libelle == "17–19 ans");

            Assert.Equal("2", tranche1113.Valeur);
            Assert.Equal("1", tranche1719.Valeur);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Resultats_examens_reels_et_etat_aucune_session()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);

            var idSessionBepc = Guid.NewGuid();
            var sessions = new List<SessionExamenApiDto> { new(idSessionBepc, TypeExamenApi.Bepc, IdAnnee, EtapeSessionExamenApi.ResultatsRecus) };
            var candidatsBepc = new List<CandidatExamenApiDto>
            {
                new(Guid.NewGuid(), IdEleve1, IdClasse6A, ResultatExamenApi.Admis),
                new(Guid.NewGuid(), IdEleve3, IdClasse6A, ResultatExamenApi.Ajourne),
            };
            var candidats = new Dictionary<Guid, IReadOnlyList<CandidatExamenApiDto>> { [idSessionBepc] = candidatsBepc };

            var vm = CreerViewModel(sessions, candidats);
            await AttendreChargementAsync(vm);

            Assert.True(vm.BepcDisponible);
            Assert.False(vm.BaccalaureatDisponible);
            Assert.Equal("1", vm.ResultatsBepc.Single(l => l.Libelle == "Admis").Valeur);
            Assert.Equal("1", vm.ResultatsBepc.Single(l => l.Libelle == "Ajourné").Valeur);
            Assert.Equal("50 %", vm.TexteTauxReussite);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task ConstruireExportTexte_contient_les_valeurs_reelles()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = CreerViewModel();
            await AttendreChargementAsync(vm);

            var (nomFichier, contenu) = vm.ConstruireExportTexte();
            var texte = System.Text.Encoding.UTF8.GetString(contenu);

            Assert.EndsWith(".txt", nomFichier);
            Assert.Contains("Effectif total : 3", texte);
            Assert.Contains("Année scolaire : 2026-2027", texte);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [AvaloniaFact]
    public void ConstructeurParameterless_resout_via_le_conteneur_sans_exception()
    {
        var vm = new StatistiquesViewModel();

        Assert.NotNull(vm);
    }
}
