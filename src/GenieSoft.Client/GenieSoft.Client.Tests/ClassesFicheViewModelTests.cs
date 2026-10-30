using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Classes;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Filet de sécurité minimal avant le recâblage sur le conteneur DI
/// (2026-09-28) : aucune couverture n'existait jusqu'ici pour
/// ClassesFicheViewModel. Ne couvre pas le comportement de l'écran (hors
/// périmètre de ce lot), seulement que le constructeur DI-testable et le
/// constructeur parameterless (résolu via ConteneurApplication) se
/// construisent sans exception.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ClassesFicheViewModelTests
{
    private sealed class FakeAffectationRepository : IAffectationEnseignantRepository
    {
        public Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AffectationEnseignantApiDto>>([]);
        public Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ArchiverAffectationEnseignantAsync(Guid affectationEnseignantId, CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class FakeInscriptionRepository : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<InscriptionApiDto>>([]);
        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeMatiereRepository : IMatiereRepository
    {
        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<MatiereApiDto>>([]);
        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ReactiverMatiereAsync(Guid matiereId, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeEnseignantRepository : IEnseignantRepository
    {
        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EnseignantApiDto>>([]);
        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeEleveRepository : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EleveApiDto>>([]);
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeClasseRepository : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ClasseApiDto>>([]);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeNiveauClasseRepository(IReadOnlyList<NiveauClasseApiDto> valeurs) : INiveauClasseRepository
    {
        public FakeNiveauClasseRepository() : this([]) { }
        public Task<IReadOnlyList<NiveauClasseApiDto>> ObtenirNiveauxClassesAsync(CancellationToken ct)
            => Task.FromResult(valeurs);
        public Task<Guid> CreerNiveauClasseAsync(CreerNiveauClasseApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ModifierNiveauClasseAsync(Guid niveauClasseId, ModifierNiveauClasseApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ArchiverNiveauClasseAsync(Guid niveauClasseId, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeAnneeScolaireRepository(IReadOnlyList<AnneeScolaireApiDto> valeurs) : IAnneeScolaireRepository
    {
        public FakeAnneeScolaireRepository() : this([]) { }
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct)
            => Task.FromResult(valeurs);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    /// <summary>Point 7.1 de l'audit — configurable par test, vide par défaut (reproduit
    /// alors "aucun appel aujourd'hui", pas "0 % de présence").</summary>
    private sealed class FakePresenceRepository(IReadOnlyList<PresenceApiDto> valeurs) : IPresenceRepository
    {
        public FakePresenceRepository() : this([]) { }
        public Task<IReadOnlyList<PresenceApiDto>> ObtenirPresencesAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerPresenceAsync(CreerPresenceApiRequest requete, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ModifierPresenceAsync(Guid id, ModifierPresenceApiRequest requete, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task JustifierAsync(Guid id, JustifierPresenceApiRequest requete, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task<IReadOnlyList<HistoriquePresenceApiDto>> ObtenirHistoriqueAsync(Guid presenceId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
    }

    [Fact]
    public void ConstructeurDiTestable_se_construit_sans_exception()
    {
        var vm = new ClassesFicheViewModel(
            new FakeAffectationRepository(), new FakeInscriptionRepository(), new FakeMatiereRepository(),
            new FakeEnseignantRepository(), new FakeEleveRepository(), new FakeClasseRepository(),
            new FakeNiveauClasseRepository(), new FakeAnneeScolaireRepository(), new FakePresenceRepository(), new DepotCreneauxFixe());

        Assert.NotNull(vm);
    }

    [AvaloniaFact]
    public void ConstructeurParameterless_resout_via_le_conteneur_sans_exception()
    {
        var vm = new ClassesFicheViewModel();

        Assert.NotNull(vm);
    }

    [Fact]
    public void NiveauEtAnneeScolaireAffiches_sont_resolus_depuis_les_vrais_referentiels_pas_figes_en_dur()
    {
        // Reproduit le bug réel (2026-09-30) : une classe créée avec le niveau
        // "4ème" affichait "3ème" sur sa fiche, car ce champ était figé en dur
        // ("3ème") indépendamment de la classe réellement consultée.
        var idNiveau4eme = Guid.NewGuid();
        var carte = new ClasseCarte(
            Guid.NewGuid(), "4ème B", CycleApi.College, TypeEnseignementApi.General, null, null,
            idNiveau4eme, Guid.NewGuid(), null, null, null, null, 0);

        SessionUtilisateur.Fermer();
        ContexteFicheClasse.Prochain = carte;
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);

            var vm = new ClassesFicheViewModel(
                new FakeAffectationRepository(), new FakeInscriptionRepository(), new FakeMatiereRepository(),
                new FakeEnseignantRepository(), new FakeEleveRepository(), new FakeClasseRepository(),
                new FakeNiveauClasseRepository([new NiveauClasseApiDto(idNiveau4eme, "4ème", CycleApi.College)]),
                new FakeAnneeScolaireRepository([]), new FakePresenceRepository(), new DepotCreneauxFixe());

            Assert.Equal("4ème", vm.NiveauAffiche);
            Assert.NotEqual("3ème", vm.NiveauAffiche);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteFicheClasse.Prochain = null;
        }
    }

    private sealed class FakeInscriptionAvecDonnees(IReadOnlyList<InscriptionApiDto> valeurs) : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeEleveAvecDonnees(IReadOnlyList<EleveApiDto> valeurs) : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
    }

    /// <summary>Point 7.1 de l'audit — remplace "8/10 présents · 96,4 % établissement" (en dur)
    /// par le vrai décompte du jour pour cette classe.</summary>
    [Fact]
    public async Task PresenceAujourdhui_calcule_le_vrai_taux_depuis_les_presences_du_jour()
    {
        var idClasse = Guid.NewGuid();
        var eleve1 = Guid.NewGuid();
        var eleve2 = Guid.NewGuid();
        var carte = new ClasseCarte(idClasse, "3ème A", CycleApi.College, TypeEnseignementApi.General, null, null, Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, 0);

        SessionUtilisateur.Fermer();
        ContexteFicheClasse.Prochain = carte;
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);

            var vm = new ClassesFicheViewModel(
                new FakeAffectationRepository(), new FakeInscriptionAvecDonnees([
                    new InscriptionApiDto(Guid.NewGuid(), eleve1, Guid.NewGuid(), idClasse, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
                    new InscriptionApiDto(Guid.NewGuid(), eleve2, Guid.NewGuid(), idClasse, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
                ]),
                new FakeMatiereRepository(), new FakeEnseignantRepository(),
                new FakeEleveAvecDonnees([
                    new EleveApiDto(eleve1, "NE-0001", "Aïcha", "Moussa", Guid.NewGuid(), true),
                    new EleveApiDto(eleve2, "NE-0002", "Boubacar", "Issa", Guid.NewGuid(), true),
                ]),
                new FakeClasseRepository(), new FakeNiveauClasseRepository(), new FakeAnneeScolaireRepository(),
                new FakePresenceRepository([
                    new PresenceApiDto(Guid.NewGuid(), eleve1, idClasse, DateTime.Today, StatutPresenceApi.Present, null, null, null),
                    new PresenceApiDto(Guid.NewGuid(), eleve2, idClasse, DateTime.Today, StatutPresenceApi.Absent, null, null, null),
                ]), new DepotCreneauxFixe());
            for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);

            Assert.True(vm.AAppelAujourdhui);
            Assert.Equal("1", vm.NombrePresentsAffiche);
            Assert.Equal(" / 2 présents", vm.EffectifPresenceAffiche);
            Assert.Equal(50m, vm.TauxPresenceAujourdhui);
            Assert.Contains("1 absent", vm.DetailPresenceAffiche);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteFicheClasse.Prochain = null;
        }
    }

    /// <summary>Distingue "aucun appel fait aujourd'hui" de "0 % de présence" — les deux
    /// afficheraient sinon le même "0" trompeur.</summary>
    [Fact]
    public async Task PresenceAujourdhui_distingue_aucun_appel_de_zero_pourcent()
    {
        var idClasse = Guid.NewGuid();
        var carte = new ClasseCarte(idClasse, "3ème A", CycleApi.College, TypeEnseignementApi.General, null, null, Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, 0);

        SessionUtilisateur.Fermer();
        ContexteFicheClasse.Prochain = carte;
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);

            var vm = new ClassesFicheViewModel(
                new FakeAffectationRepository(), new FakeInscriptionRepository(), new FakeMatiereRepository(),
                new FakeEnseignantRepository(), new FakeEleveRepository(), new FakeClasseRepository(),
                new FakeNiveauClasseRepository(), new FakeAnneeScolaireRepository(), new FakePresenceRepository(), new DepotCreneauxFixe());
            for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);

            Assert.False(vm.AAppelAujourdhui);
            Assert.Equal("—", vm.NombrePresentsAffiche);
            Assert.Equal("Appel non fait", vm.TauxPresenceAffiche);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteFicheClasse.Prochain = null;
        }
    }

    /// <summary>Point 7.1 de l'audit — remplace « 20 h de cours par semaine, du lundi au vendredi »
    /// (texte figé, identique pour toutes les classes) par le résumé réel des créneaux de cette
    /// classe ; les créneaux d'une autre classe ne comptent pas.</summary>
    [Fact]
    public async Task ResumeEmploiDuTemps_est_calcule_depuis_les_creneaux_de_cette_classe_seulement()
    {
        var idClasse = Guid.NewGuid();
        var carte = new ClasseCarte(idClasse, "3ème A", CycleApi.College, TypeEnseignementApi.General, null, null, Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, 0);
        var annee = Guid.NewGuid();
        CreneauEdtApiDto Cours(Guid classe, int jour, int debut, int fin) =>
            new(Guid.NewGuid(), classe, Guid.NewGuid(), Guid.NewGuid(), annee, jour, TimeSpan.FromHours(debut), TimeSpan.FromHours(fin), null);

        SessionUtilisateur.Fermer();
        ContexteFicheClasse.Prochain = carte;
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);

            var vm = new ClassesFicheViewModel(
                new FakeAffectationRepository(), new FakeInscriptionRepository(), new FakeMatiereRepository(),
                new FakeEnseignantRepository(), new FakeEleveRepository(), new FakeClasseRepository(),
                new FakeNiveauClasseRepository(), new FakeAnneeScolaireRepository(), new FakePresenceRepository(),
                new DepotCreneauxFixe([
                    Cours(idClasse, 1, 8, 10),
                    Cours(idClasse, 3, 14, 15),
                    Cours(Guid.NewGuid(), 5, 8, 12),   // une autre classe : ne compte pas
                ]));
            for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);

            Assert.Equal("3 h de cours par semaine, le lundi et le mercredi.", vm.ResumeEmploiDuTemps);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteFicheClasse.Prochain = null;
        }
    }

    [Fact]
    public async Task ResumeEmploiDuTemps_dit_qu_aucun_cours_n_est_programme_pour_une_classe_sans_creneau()
    {
        var carte = new ClasseCarte(Guid.NewGuid(), "3ème A", CycleApi.College, TypeEnseignementApi.General, null, null, Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, 0);

        SessionUtilisateur.Fermer();
        ContexteFicheClasse.Prochain = carte;
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);

            var vm = new ClassesFicheViewModel(
                new FakeAffectationRepository(), new FakeInscriptionRepository(), new FakeMatiereRepository(),
                new FakeEnseignantRepository(), new FakeEleveRepository(), new FakeClasseRepository(),
                new FakeNiveauClasseRepository(), new FakeAnneeScolaireRepository(), new FakePresenceRepository(),
                new DepotCreneauxFixe());
            for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);

            Assert.Equal("Aucun cours programmé pour le moment.", vm.ResumeEmploiDuTemps);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteFicheClasse.Prochain = null;
        }
    }

    /// <summary>"Faire l'appel" était inerte ("cible un écran qui n'existe pas encore") —
    /// navigue désormais vers Présences avec cette classe présélectionnée.</summary>
    [Fact]
    public void FaireAppel_preselectionne_la_classe_et_demande_la_navigation()
    {
        var idClasse = Guid.NewGuid();
        var carte = new ClasseCarte(idClasse, "3ème A", CycleApi.College, TypeEnseignementApi.General, null, null, Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, 0);

        SessionUtilisateur.Fermer();
        ContexteFicheClasse.Prochain = carte;
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = new ClassesFicheViewModel(
                new FakeAffectationRepository(), new FakeInscriptionRepository(), new FakeMatiereRepository(),
                new FakeEnseignantRepository(), new FakeEleveRepository(), new FakeClasseRepository(),
                new FakeNiveauClasseRepository(), new FakeAnneeScolaireRepository(), new FakePresenceRepository(), new DepotCreneauxFixe());

            string? cleDemandee = null;
            vm.NavigationDemandee += (_, cle) => cleDemandee = cle;
            vm.FaireAppelCommand.Execute(null);

            Assert.Equal(idClasse, ContextePresencesClasse.Prochain);
            Assert.Equal("presences", cleDemandee);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteFicheClasse.Prochain = null;
            ContextePresencesClasse.Prochain = null;
        }
    }

    // ---------- Bouton retour (2026-10-27 : il était inerte, sans commande) ----------

    private static ClassesFicheViewModel CreerFicheClasse() => new(
        new FakeAffectationRepository(), new FakeInscriptionRepository(), new FakeMatiereRepository(),
        new FakeEnseignantRepository(), new FakeEleveRepository(), new FakeClasseRepository(),
        new FakeNiveauClasseRepository(), new FakeAnneeScolaireRepository(), new FakePresenceRepository(), new DepotCreneauxFixe());

    [Fact]
    public void Le_bouton_retour_ramene_a_la_liste_des_classes_par_defaut()
    {
        ContexteFicheClasse.Origine = null;
        var vm = CreerFicheClasse();
        string? destination = null;
        vm.NavigationDemandee += (_, cible) => destination = cible;

        vm.RetourCommand.Execute(null);

        Assert.Equal("classes", destination);
        Assert.Equal("Retour à la liste des classes", vm.LibelleRetour);
    }

    [Fact]
    public void Ouverte_depuis_le_tableau_de_bord_enseignant_la_fiche_y_ramene()
    {
        var contexteRepose = false;
        ContexteFicheClasse.Origine = new OrigineNavigation("enseignants-tableau-de-bord", "Tableau de bord enseignant", () => contexteRepose = true);
        var vm = CreerFicheClasse();
        string? destination = null;
        vm.NavigationDemandee += (_, cible) => destination = cible;

        vm.RetourCommand.Execute(null);

        Assert.Equal("enseignants-tableau-de-bord", destination);
        Assert.True(contexteRepose);
        Assert.Equal("Tableau de bord enseignant", vm.FilAriane[0].Texte);
        Assert.Null(ContexteFicheClasse.Origine);
    }

    [Fact]
    public void Faire_l_appel_n_est_propose_qu_avec_presence_creer()
    {
        ClassesFicheViewModel Creer() => new(
            new FakeAffectationRepository(), new FakeInscriptionRepository(), new FakeMatiereRepository(),
            new FakeEnseignantRepository(), new FakeEleveRepository(), new FakeClasseRepository(),
            new FakeNiveauClasseRepository([]), new FakeAnneeScolaireRepository([]), new FakePresenceRepository(), new DepotCreneauxFixe());
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            Assert.False(Creer().PeutFaireAppel);

            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", [CodesPermission.PresenceCreer]);
            Assert.True(Creer().PeutFaireAppel);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    /// <summary>Boutons d'écriture masqués sans le droit du service local (2026-10-30) : un compte qui consulte ne voit pas ce qu'il ne peut pas faire. Signalé sur un compte Enseignant.</summary>
    [Fact]
    public void Modifier_et_archiver_sont_masques_sans_leur_droit()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = new ClassesFicheViewModel();
            Assert.False(vm.PeutModifier);
            Assert.False(vm.PeutArchiver);

            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", [CodesPermission.ClasseModifier, CodesPermission.ClasseArchiver]);
            vm = new ClassesFicheViewModel();
            Assert.True(vm.PeutModifier);
            Assert.True(vm.PeutArchiver);
        }
        finally { SessionUtilisateur.Fermer(); }
    }
}
