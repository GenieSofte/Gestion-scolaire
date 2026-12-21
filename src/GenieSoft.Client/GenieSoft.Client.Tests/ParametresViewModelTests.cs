using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Services;
using GenieSoft.Client.ViewModels.Parametres;
using GenieSoft.Client.Views.Parametres;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre la réécriture du 2026-09-20 (recommandation UX/UI validée) : Secteur
/// (lecture seule, fixé à l'Amorçage), Types d'enseignement actifs
/// (activation réelle et définitive), Filières professionnelles et Grille
/// tarifaire (Secteur × Type d'enseignement) sont désormais réels — le reste
/// de l'écran (Trimestres, Types d'évaluation, Sécurité, Apparence) reste
/// hors périmètre de ce lot.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ParametresViewModelTests
{
    private static readonly Guid IdTypeFrais = Guid.NewGuid();
    private static readonly Guid IdPeriodeFrais = Guid.NewGuid();
    private static readonly Guid IdTypeFiliere = Guid.NewGuid();

    private sealed class FakeEtablissementRepository : IEtablissementRepository
    {
        public EtablissementApiDto Etablissement { get; set; } = new(
            Guid.NewGuid(), "Complexe Scolaire Le Sahel", SecteurApi.Prive, "Niamey", null, "+22790000000", "contact@sahel.ne",
            null, "Amadou Sahel", "Directeur", "AG-2026-001", 10m, 5, 60, true, true,
            // Comme après les migrations du référentiel des pays (RAPPORT.md §128) : l'intitulé de l'État est obligatoire.
            NomPays: "Niger", IntituleEtat: "République du Niger", DirectionRegionale: "D.R.E.S");

        public ModifierIdentiteEtablissementApiRequest? DerniereModification { get; private set; }
        public ModifierParametresAcademiquesEtablissementApiRequest? DerniereModificationAcademique { get; private set; }

        public Task<EtablissementApiDto> ObtenirEtablissementAsync(CancellationToken ct) => Task.FromResult(Etablissement);

        public Task ModifierIdentiteAsync(ModifierIdentiteEtablissementApiRequest requete, CancellationToken ct)
        {
            DerniereModification = requete;
            return Task.CompletedTask;
        }

        public Task ModifierParametresAcademiquesAsync(ModifierParametresAcademiquesEtablissementApiRequest requete, CancellationToken ct)
        {
            DerniereModificationAcademique = requete;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeAnneeScolaireRepository : IAnneeScolaireRepository
    {
        public List<AnneeScolaireApiDto> Annees { get; } = [];

        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>(Annees.ToList());

        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct)
        {
            var dto = new AnneeScolaireApiDto(Guid.NewGuid(), requete.Libelle, requete.DateDebut, requete.DateFin);
            Annees.Add(dto);
            return Task.FromResult(dto.Id);
        }

        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct)
        {
            var index = Annees.FindIndex(a => a.Id == anneeScolaireId);
            Annees[index] = new AnneeScolaireApiDto(anneeScolaireId, requete.Libelle, requete.DateDebut, requete.DateFin);
            return Task.CompletedTask;
        }

        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct)
        {
            Annees.RemoveAll(a => a.Id == anneeScolaireId);
            return Task.CompletedTask;
        }
    }

    private sealed class FakePeriodeNotationRepository : IPeriodeNotationRepository
    {
        public List<PeriodeNotationApiDto> Periodes { get; } = [];

        public Task<IReadOnlyList<PeriodeNotationApiDto>> ObtenirPeriodesNotationAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<PeriodeNotationApiDto>>(Periodes.ToList());

        public Task<Guid> CreerPeriodeNotationAsync(CreerPeriodeNotationApiRequest requete, CancellationToken ct)
        {
            var dto = new PeriodeNotationApiDto(Guid.NewGuid(), requete.AnneeScolaireId, requete.Nom, requete.DateDebut, requete.DateFin, false, false);
            Periodes.Add(dto);
            return Task.FromResult(dto.Id);
        }

        public Task ModifierPeriodeNotationAsync(Guid periodeNotationId, ModifierPeriodeNotationApiRequest requete, CancellationToken ct)
        {
            var index = Periodes.FindIndex(p => p.Id == periodeNotationId);
            var existante = Periodes[index];
            Periodes[index] = existante with { Nom = requete.Nom, DateDebut = requete.DateDebut, DateFin = requete.DateFin };
            return Task.CompletedTask;
        }

        public Task ArchiverPeriodeNotationAsync(Guid periodeNotationId, CancellationToken ct)
        {
            Periodes.RemoveAll(p => p.Id == periodeNotationId);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeNiveauClasseRepository : INiveauClasseRepository
    {
        public List<NiveauClasseApiDto> Niveaux { get; } = [];

        public Task<IReadOnlyList<NiveauClasseApiDto>> ObtenirNiveauxClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<NiveauClasseApiDto>>(Niveaux.ToList());

        public Task<Guid> CreerNiveauClasseAsync(CreerNiveauClasseApiRequest requete, CancellationToken ct)
        {
            var dto = new NiveauClasseApiDto(Guid.NewGuid(), requete.Nom, requete.Cycle);
            Niveaux.Add(dto);
            return Task.FromResult(dto.Id);
        }

        public Task ModifierNiveauClasseAsync(Guid niveauClasseId, ModifierNiveauClasseApiRequest requete, CancellationToken ct)
        {
            var index = Niveaux.FindIndex(n => n.Id == niveauClasseId);
            Niveaux[index] = Niveaux[index] with { Nom = requete.Nom };
            return Task.CompletedTask;
        }

        public Task ArchiverNiveauClasseAsync(Guid niveauClasseId, CancellationToken ct)
        {
            Niveaux.RemoveAll(n => n.Id == niveauClasseId);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeTypeEvaluationRepository : ITypeEvaluationRepository
    {
        public List<TypeEvaluationApiDto> Types { get; } = [];

        public Task<IReadOnlyList<TypeEvaluationApiDto>> ObtenirTypesEvaluationAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<TypeEvaluationApiDto>>(Types.ToList());

        public Task<Guid> CreerTypeEvaluationAsync(CreerTypeEvaluationApiRequest requete, CancellationToken ct)
        {
            var dto = new TypeEvaluationApiDto(Guid.NewGuid(), requete.Code, requete.Libelle, Systeme: false);
            Types.Add(dto);
            return Task.FromResult(dto.Id);
        }

        public Task ModifierTypeEvaluationAsync(Guid typeEvaluationId, ModifierTypeEvaluationApiRequest requete, CancellationToken ct)
        {
            var index = Types.FindIndex(t => t.Id == typeEvaluationId);
            Types[index] = Types[index] with { Code = requete.Code, Libelle = requete.Libelle };
            return Task.CompletedTask;
        }

        public Task ArchiverTypeEvaluationAsync(Guid typeEvaluationId, CancellationToken ct)
        {
            Types.RemoveAll(t => t.Id == typeEvaluationId);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeStatutEleveRepository : IStatutEleveRepository
    {
        public List<StatutEleveApiDto> Statuts { get; } = [];

        public Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEleveApiDto>>(Statuts.ToList());

        public Task<Guid> CreerStatutEleveAsync(CreerStatutEleveApiRequest requete, CancellationToken ct)
        {
            var dto = new StatutEleveApiDto(Guid.NewGuid(), requete.Code, requete.Libelle, Systeme: false, requete.CompteCommeActif);
            Statuts.Add(dto);
            return Task.FromResult(dto.Id);
        }
    }

    private sealed class FakeStatutEnseignantRepository : IStatutEnseignantRepository
    {
        public List<StatutEnseignantApiDto> Statuts { get; } = [];

        public Task<IReadOnlyList<StatutEnseignantApiDto>> ObtenirStatutsEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEnseignantApiDto>>(Statuts.ToList());

        public Task<Guid> CreerStatutEnseignantAsync(CreerStatutEnseignantApiRequest requete, CancellationToken ct)
        {
            var dto = new StatutEnseignantApiDto(Guid.NewGuid(), requete.Code, requete.Libelle, Systeme: false);
            Statuts.Add(dto);
            return Task.FromResult(dto.Id);
        }
    }

    private sealed class FakeUtilisateurRepository : IUtilisateurRepository
    {
        public ChangerMotDePasseApiRequest? DerniereDemande { get; private set; }
        public Exception? Echec { get; set; }

        public Task<IReadOnlyList<UtilisateurApiDto>> ObtenirUtilisateursAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<CreerUtilisateurResultat> CreerUtilisateurAsync(CreerUtilisateurApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task<string> ReinitialiserMotDePasseAsync(Guid utilisateurId, string motDePasseAdministrateur, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifAsync(Guid utilisateurId, bool actif, CancellationToken ct) => throw new NotSupportedException();
        public Task AssignerRoleAsync(Guid utilisateurId, Guid roleId, CancellationToken ct) => throw new NotSupportedException();

        public Task ChangerMonMotDePasseAsync(ChangerMotDePasseApiRequest requete, CancellationToken ct)
        {
            DerniereDemande = requete;
            if (Echec is not null) throw Echec;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeAppareilRepository : IAppareilRepository
    {
        public Task<IReadOnlyList<AppareilApiDto>> ObtenirAppareilsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AppareilApiDto>>([new AppareilApiDto(Guid.NewGuid(), "Tablette Secrétariat", "Android", DateTime.UtcNow)]);
    }

    private sealed class FakeTypeEnseignementRepository : IEtablissementTypeEnseignementRepository
    {
        private readonly List<TypeEnseignementActifApiDto> _actifs = [];
        public bool EchouerActivation { get; set; }

        public Task<IReadOnlyList<TypeEnseignementActifApiDto>> ObtenirTypesEnseignementActifsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<TypeEnseignementActifApiDto>>(_actifs.ToList());

        public Task<Guid> ActiverTypeEnseignementAsync(ActiverTypeEnseignementApiRequest requete, CancellationToken ct)
        {
            if (EchouerActivation) throw new AppelApiEchoueException("Déjà activé.");
            var dto = new TypeEnseignementActifApiDto(Guid.NewGuid(), requete.TypeEnseignement, DateTime.UtcNow);
            _actifs.Add(dto);
            return Task.FromResult(dto.Id);
        }
    }

    private sealed class FakeCycleActifRepository : IEtablissementCycleActifRepository
    {
        private readonly List<EtablissementCycleActifApiDto> _actifs = [];
        public bool EchouerActivation { get; set; }

        public Task<IReadOnlyList<EtablissementCycleActifApiDto>> ObtenirCyclesActifsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EtablissementCycleActifApiDto>>(_actifs.ToList());

        public Task<Guid> ActiverCycleAsync(ActiverCycleApiRequest requete, CancellationToken ct)
        {
            if (EchouerActivation) throw new AppelApiEchoueException("Déjà activé.");
            var dto = new EtablissementCycleActifApiDto(Guid.NewGuid(), requete.Cycle, DateTime.UtcNow);
            _actifs.Add(dto);
            return Task.FromResult(dto.Id);
        }
    }

    private sealed class FakeTypeFiliereRepository : ITypeFiliereRepository
    {
        public List<TypeFiliereApiDto> Types { get; } = [];

        public Task<IReadOnlyList<TypeFiliereApiDto>> ObtenirTypesFilieresAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<TypeFiliereApiDto>>(Types.ToList());

        public Task<Guid> CreerTypeFiliereAsync(CreerTypeFiliereApiRequest requete, CancellationToken ct)
        {
            var dto = new TypeFiliereApiDto(Guid.NewGuid(), requete.Code, requete.Nom, Systeme: false);
            Types.Add(dto);
            return Task.FromResult(dto.Id);
        }
    }

    private sealed class FakeFiliereRepository : IFiliereRepository
    {
        public List<FiliereApiDto> Filieres { get; } = [];

        public Task<IReadOnlyList<FiliereApiDto>> ObtenirFilieresAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<FiliereApiDto>>(Filieres.ToList());

        public Task<Guid> CreerFiliereAsync(CreerFiliereApiRequest requete, CancellationToken ct)
        {
            var dto = new FiliereApiDto(Guid.NewGuid(), requete.Nom, requete.TypeFiliereId);
            Filieres.Add(dto);
            return Task.FromResult(dto.Id);
        }

        public Task ModifierFiliereAsync(Guid filiereId, ModifierFiliereApiRequest requete, CancellationToken ct)
        {
            var index = Filieres.FindIndex(f => f.Id == filiereId);
            Filieres[index] = Filieres[index] with { Nom = requete.Nom };
            return Task.CompletedTask;
        }

        public Task ArchiverFiliereAsync(Guid filiereId, CancellationToken ct)
        {
            Filieres.RemoveAll(f => f.Id == filiereId);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeTypeFraisRepository : ITypeFraisRepository
    {
        public Task<IReadOnlyList<TypeFraisApiDto>> ObtenirTypesFraisAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<TypeFraisApiDto>>([new TypeFraisApiDto(IdTypeFrais, "Scolarité", null, true, true, null, true, null)]);
        public Task<Guid> CreerTypeFraisAsync(CreerTypeFraisApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverTypeFraisAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
        public Task RenommerTypeFraisAsync(Guid id, string nom, CancellationToken ct) => throw new NotSupportedException();
        public Task RestaurerTypeFraisAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
        public Task DefinirRecurrenceTypeFraisAsync(Guid id, bool recurrent, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakePeriodeFraisRepository : IPeriodeFraisRepository
    {
        public Task<IReadOnlyList<PeriodeFraisApiDto>> ObtenirPeriodesFraisAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<PeriodeFraisApiDto>>([new PeriodeFraisApiDto(IdPeriodeFrais, "ANNUEL", "Annuel", true, null)]);
        public Task<Guid> CreerPeriodeFraisAsync(CreerPeriodeFraisApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverPeriodeFraisAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
        public Task RenommerPeriodeFraisAsync(Guid id, string libelle, CancellationToken ct) => throw new NotSupportedException();
        public Task RestaurerPeriodeFraisAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeGrilleTarifaireRepository : IGrilleTarifaireRepository
    {
        public List<GrilleTarifaireApiDto> Grilles { get; } = [];

        public Task<IReadOnlyList<GrilleTarifaireApiDto>> ObtenirGrillesTarifairesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<GrilleTarifaireApiDto>>(Grilles.ToList());

        public Task<Guid> CreerGrilleTarifaireAsync(CreerGrilleTarifaireApiRequest requete, CancellationToken ct)
        {
            var dto = new GrilleTarifaireApiDto(Guid.NewGuid(), requete.TypeFraisId, "Scolarité", requete.PeriodeFraisId, "Annuel", requete.Secteur, requete.TypeEnseignement, requete.Montant);
            Grilles.Add(dto);
            return Task.FromResult(dto.Id);
        }

        public Task ModifierGrilleTarifaireAsync(Guid grilleTarifaireId, ModifierGrilleTarifaireApiRequest requete, CancellationToken ct)
        {
            var index = Grilles.FindIndex(g => g.Id == grilleTarifaireId);
            Grilles[index] = Grilles[index] with { Montant = requete.Montant };
            return Task.CompletedTask;
        }

        public Task ArchiverGrilleTarifaireAsync(Guid grilleTarifaireId, CancellationToken ct)
        {
            Grilles.RemoveAll(g => g.Id == grilleTarifaireId);
            return Task.CompletedTask;
        }

        public Task<decimal?> ResoudreMontantSuggereAsync(Guid typeFraisId, Guid periodeFraisId, Guid classeId, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private static (ParametresViewModel vm, FakeEtablissementRepository etab, FakeTypeEnseignementRepository typesEns,
        FakeTypeFiliereRepository typesFil, FakeFiliereRepository filieres, FakeGrilleTarifaireRepository grilles,
        FakeAnneeScolaireRepository annees, FakePeriodeNotationRepository periodes, FakeNiveauClasseRepository niveaux,
        FakeTypeEvaluationRepository typesEval, FakeUtilisateurRepository utilisateurs, FakeAppareilRepository appareils,
        FakeStatutEleveRepository statuts, FakeStatutEnseignantRepository statutsEns) CreerViewModel()
    {
        var etab = new FakeEtablissementRepository();
        var typesEns = new FakeTypeEnseignementRepository();
        var cycles = new FakeCycleActifRepository();
        var typesFil = new FakeTypeFiliereRepository();
        var filieres = new FakeFiliereRepository();
        var grilles = new FakeGrilleTarifaireRepository();
        var annees = new FakeAnneeScolaireRepository();
        var periodes = new FakePeriodeNotationRepository();
        var niveaux = new FakeNiveauClasseRepository();
        var typesEval = new FakeTypeEvaluationRepository();
        var utilisateurs = new FakeUtilisateurRepository();
        var appareils = new FakeAppareilRepository();
        var statuts = new FakeStatutEleveRepository();
        var statutsEns = new FakeStatutEnseignantRepository();
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid()); // ServiceCodesSecours lit la configuration du poste

        var vm = new ParametresViewModel(
            etab, typesEns, cycles, typesFil, filieres, new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), grilles,
            annees, periodes, niveaux, typesEval, utilisateurs, appareils, statuts, statutsEns);

        return (vm, etab, typesEns, typesFil, filieres, grilles, annees, periodes, niveaux, typesEval, utilisateurs, appareils, statuts, statutsEns);
    }

    private static async Task AttendreAsync(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++) await Task.Delay(10);
    }

    // Constructeur_charge_lidentite_reelle_et_le_secteur_en_lecture_seule,
    // EnregistrerIdentiteAsync_transmet_les_champs_modifies et
    // ActiverTypeGeneral_active_reellement_puis_devient_non_reactivable ont
    // déménagé dans ParametresGeneralViewModelTests.cs (découpage du
    // 2026-09-28, onglet Général extrait dans sa propre classe).

    // AjouterFiliereAsync_refuse_si_aucun_type_de_filiere_nexiste,
    // AjouterTypeFiliere_puis_AjouterFiliere_reussissent,
    // EnregistrerParametresAcademiquesAsync_transmet_les_valeurs_reelles,
    // AjouterNiveauClasseAsync_ajoute_le_niveau_dans_le_bon_cycle,
    // AjouterTypeEvaluationAsync_refuse_un_code_vide,
    // AjouterAnneeScolaireAsync_puis_AjouterTrimestreAsync_reussissent et
    // AjouterTrimestreAsync_refuse_un_chevauchement ont déménagé dans
    // ParametresAcademiqueViewModelTests.cs (découpage du 2026-09-28, onglet
    // Académique extrait dans sa propre classe).

    // AjouterGrilleTarifaireAsync_refuse_un_montant_non_positif et
    // AjouterGrilleTarifaireAsync_reussit_et_projette_la_ligne_affichee ont
    // déménagé dans ParametresFraisViewModelTests.cs (découpage du
    // 2026-09-28, onglet Frais de scolarité extrait dans sa propre classe).

    // ChangerMotDePasseAsync_refuse_un_mot_de_passe_trop_court,
    // ChangerMotDePasseAsync_reussit_et_vide_les_champs et
    // Constructeur_charge_les_postes_synchronises ont déménagé dans
    // ParametresSecuriteViewModelTests.cs (découpage du 2026-09-28, onglet
    // Compte et sécurité extrait dans sa propre classe).

    [Fact]
    public void VoirJournalAudit_demande_la_navigation_vers_lecran_journal_audit()
    {
        var (vm, _, _, _, _, _, _, _, _, _, _, _, _, _) = CreerViewModel();

        string? cible = null;
        vm.NavigationDemandee += (_, cle) => cible = cle;
        vm.VoirJournalAuditCommand.Execute(null);

        Assert.Equal("journal-audit", cible);
    }

    // SelectionnerThemeSombre_met_a_jour_les_proprietes_derivees a déménagé
    // dans ParametresApparenceViewModelTests.cs (découpage du 2026-09-28,
    // onglet Apparence extrait dans sa propre classe).

    /// <summary>"Mon profil" du badge du pied de sidebar (Controls/AppShell,
    /// RAPPORT.md) pose ContexteParametres.OngletInitial juste avant de
    /// naviguer ici — le constructeur doit le lire une seule fois puis le
    /// remettre à null, même patron que ContextePremiereConnexion.</summary>
    [Fact]
    public void Constructeur_souvre_sur_longlet_pose_par_ContexteParametres()
    {
        ContexteParametres.OngletInitial = "securite";
        try
        {
            var (vm, _, _, _, _, _, _, _, _, _, _, _, _, _) = CreerViewModel();

            Assert.Equal("securite", vm.OngletCle);
            Assert.True(vm.OngletEstSecurite);
            Assert.Null(ContexteParametres.OngletInitial);
        }
        finally
        {
            ContexteParametres.OngletInitial = null;
        }
    }

    [Fact]
    public void Constructeur_reste_sur_longlet_general_sans_ContexteParametres()
    {
        ContexteParametres.OngletInitial = null;

        var (vm, _, _, _, _, _, _, _, _, _, _, _, _, _) = CreerViewModel();

        Assert.Equal("general", vm.OngletCle);
    }

    [Theory]
    [InlineData(new string[] { }, "apparence")]
    [InlineData(new[] { CodesPermission.AnneeScolaireConsulter }, "academique")]
    [InlineData(new[] { CodesPermission.EtablissementConsulter }, "general")]
    public void OngletCle_se_redirige_vers_le_premier_onglet_visible_pour_le_role_connecte(string[] permissions, string ongletAttendu)
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", permissions);
        try
        {
            var vm = CreerViewModel().vm;

            Assert.Equal(ongletAttendu, vm.OngletCle);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public void OngletVisibleApparence_est_toujours_vrai()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", []);
        try
        {
            var vm = CreerViewModel().vm;

            Assert.True(vm.OngletVisibleApparence);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    // Filet de sécurité (2026-10-17, Task 10 du sous-projet 1) : vérifie en un seul test, pour
    // les 4 rôles non-admin et avec les VRAIES permissions "Consulter" de chaque rôle (copiées de
    // RolePermissionConfiguration.cs), que les 5 onglets Paramètres respectent exactement la
    // table de visibilité des Global Constraints. Complète AppShellVisibiliteEcransTests (qui
    // couvre les 2 items de sidebar Finances/Utilisateurs) pour les 5 lignes restantes de la
    // table : Général/Académique/Frais/Sécurité/Apparence.
    // Chaque liste inclut AppareilConsulter (socle de synchro commun aux 4 rôles non-admin,
    // sans rapport avec ce sous-projet) et, pour Enseignant, PeriodeNotationConsulter (accordé à
    // Enseignant pour une raison métier sans rapport avec Académique) : sans ces deux ajouts, une
    // régression qui réintroduirait l'un de ces codes dans une garde OngletVisible* (le bug
    // corrigé aux tâches 7/8/9, voir progress.md) passerait ces tests inaperçue.
    [Theory]
    [InlineData("Enseignant", false, false, false, false, true)]
    [InlineData("Secretariat", false, true, false, false, true)]
    [InlineData("Comptable", false, false, true, false, true)]
    [InlineData("VieScolaire", false, false, false, false, true)]
    public void La_table_de_visibilite_des_onglets_Parametres_du_sous_projet_1_est_respectee(
        string role,
        bool general, bool academique, bool frais, bool securite, bool apparence)
    {
        var permissions = role switch
        {
            "Secretariat" => new[] { CodesPermission.AnneeScolaireConsulter, CodesPermission.PeriodeNotationConsulter, CodesPermission.AppareilConsulter },
            "Comptable" => new[] { CodesPermission.PaiementConsulter, CodesPermission.DepenseConsulter, CodesPermission.TypeFraisConsulter, CodesPermission.PeriodeFraisConsulter, CodesPermission.GrilleTarifaireConsulter, CodesPermission.AppareilConsulter },
            "Enseignant" => new[] { CodesPermission.PeriodeNotationConsulter, CodesPermission.AppareilConsulter },
            "VieScolaire" => new[] { CodesPermission.AppareilConsulter },
            _ => throw new ArgumentOutOfRangeException(nameof(role)),
        };
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), role, permissions);
        try
        {
            var vm = CreerViewModel().vm;

            Assert.Equal(general, vm.OngletVisibleGeneral);
            Assert.Equal(academique, vm.OngletVisibleAcademique);
            Assert.Equal(frais, vm.OngletVisibleFrais);
            Assert.Equal(securite, vm.OngletVisibleSecurite);
            Assert.Equal(apparence, vm.OngletVisibleApparence);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>Même préoccupation que ElevesListeViewFlyoutTests (Fix 7) : les menus « … » de l'onglet Académique relient leurs Command via
    /// <c>((vm:NiveauxFilieresViewModel)DataContext).XCommand, ElementName=RacineNiveaux</c> depuis l'intérieur d'un Button.Flyout — donc,
    /// une fois ouvert, dans un Popup séparé de l'arbre visuel. La compilation XAML ne garantit jamais que la résolution de NameScope à
    /// l'exécution retrouve l'élément nommé depuis ce Popup ; ce test ouvre RÉELLEMENT un Flyout (celui du niveau « 6ème », dans la
    /// section « Niveaux et filières » refondue au §96) et vérifie que son bouton « Modifier » expose bien la même instance que
    /// <c>Academique.Niveaux.ModifierNiveauCommand</c>. La même syntaxe étant utilisée pour tous les autres menus des sections, une
    /// résolution réussie ici vaut pour tous.</summary>
    [AvaloniaFact]
    public async Task LeMenuDUnNiveauScolaireResoutSaCommandeViaElementName()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());

        var (vm, _, _, _, _, _, _, _, _, _, _, _, _, _) = CreerViewModel();
        await vm.Academique.Niveaux.ChargerAsync();
        vm.OngletCle = "academique";
        vm.Academique.SectionCle = "niveaux";
        vm.Academique.Niveaux.Cycles[2].Niveaux.Add(new LigneNiveau(new NiveauClasseApiDto(Guid.NewGuid(), "6ème", CycleApi.College)));

        var vue = new ParametresView { DataContext = vm };
        var fenetre = RealiserParametres(vue);
        try
        {
            var boutonMenu = vue.GetVisualDescendants()
                .OfType<Button>()
                .FirstOrDefault(b => b.Flyout is Flyout && Avalonia.Automation.AutomationProperties.GetName(b) == "Actions sur le niveau 6ème");
            Assert.True(boutonMenu is not null, "Le menu « … » du niveau 6ème est introuvable dans la vue réalisée.");

            var flyout = (Flyout)boutonMenu!.Flyout!;
            flyout.ShowAt(boutonMenu);

            var contenuFlyout = flyout.Content as Control;
            Assert.NotNull(contenuFlyout);

            var texteModifier = contenuFlyout!.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault(t => t.Text == "Modifier");
            Assert.True(texteModifier is not null, "Aucun TextBlock « Modifier » trouvé dans le contenu ouvert du Flyout.");

            var boutonModifier = texteModifier!.GetVisualAncestors().OfType<Button>().FirstOrDefault();
            Assert.True(boutonModifier is not null, "Le TextBlock « Modifier » n'est enveloppé par aucun Button ancêtre.");

            Assert.NotNull(boutonModifier!.Command);
            Assert.Same(vm.Academique.Niveaux.ModifierNiveauCommand, boutonModifier.Command);
        }
        finally { fenetre.Close(); }
    }

    // ---------- Refonte de l'onglet Académique (RAPPORT.md §96) : navigation entre sections et barre d'enregistrement des règles ----------

    [Fact]
    public void L_onglet_Academique_s_ouvre_sur_les_annees_et_une_seule_section_est_choisie_a_la_fois()
    {
        var (vm, _, _, _, _, _, _, _, _, _, _, _, _, _) = CreerViewModel();

        Assert.True(vm.Academique.SectionEstAnnees);

        foreach (var (cle, estActive) in new (string, Func<ParametresAcademiqueViewModel, bool>)[]
        {
            ("regles", a => a.SectionEstRegles), ("niveaux", a => a.SectionEstNiveaux), ("evaluations", a => a.SectionEstEvaluations),
            ("statuts-eleves", a => a.SectionEstStatutsEleves), ("statuts-enseignants", a => a.SectionEstStatutsEnseignants), ("annees", a => a.SectionEstAnnees),
        })
        {
            vm.Academique.SelectionnerSectionCommand.Execute(cle);

            Assert.Equal(cle, vm.Academique.SectionCle);
            Assert.True(estActive(vm.Academique));
            var actives = new[]
            {
                vm.Academique.SectionEstAnnees, vm.Academique.SectionEstRegles, vm.Academique.SectionEstNiveaux,
                vm.Academique.SectionEstEvaluations, vm.Academique.SectionEstStatutsEleves, vm.Academique.SectionEstStatutsEnseignants,
            };
            Assert.Single(actives, a => a);
        }
    }

    [Fact]
    public void Le_mode_compact_de_l_ecran_est_propage_a_chacune_des_sections()
    {
        var (vm, _, _, _, _, _, _, _, _, _, _, _, _, _) = CreerViewModel();

        vm.EstCompact = true;

        Assert.True(vm.Academique.EstCompact);
        Assert.True(vm.Academique.Annees.EstCompact);
        Assert.True(vm.Academique.Regles.EstCompact);
        Assert.True(vm.Academique.Niveaux.EstCompact);
        Assert.True(vm.Academique.TypesEvaluation.EstCompact);
        Assert.True(vm.Academique.StatutsEleves.EstCompact);
        Assert.True(vm.Academique.StatutsEnseignants.EstCompact);

        vm.EstCompact = false;

        Assert.False(vm.Academique.Annees.EstCompact);
    }

    [Fact]
    public async Task La_barre_des_regles_et_le_garde_de_sortie_suivent_les_modifications_de_la_section_Regles()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        var (vm, _, _, _, _, _, _, _, _, _, _, _, _, _) = CreerViewModel();
        await vm.Academique.Regles.ChargerAsync();
        vm.OngletCle = "academique";
        vm.Academique.SelectionnerSectionCommand.Execute("regles");

        Assert.False(vm.BarreReglesVisible);
        Assert.False(vm.ADesChangementsNonEnregistres);

        vm.Academique.Regles.DelaiJustificationAbsenceJours = 33m;

        Assert.True(vm.BarreReglesVisible);
        Assert.True(vm.ADesChangementsNonEnregistres);
        Assert.Contains("règles académiques", vm.MessageAvantDeQuitter);
        Assert.DoesNotContain("informations de l'établissement", vm.MessageAvantDeQuitter);

        // Changer de section masque la barre (elle ne concerne que « Règles ») mais la saisie est conservée et le garde reste actif.
        vm.Academique.SelectionnerSectionCommand.Execute("niveaux");
        Assert.False(vm.BarreReglesVisible);
        Assert.True(vm.ADesChangementsNonEnregistres);
        Assert.Equal(33m, vm.Academique.Regles.DelaiJustificationAbsenceJours);

        vm.Academique.SelectionnerSectionCommand.Execute("regles");
        Assert.True(vm.BarreReglesVisible);

        // Même chose en changeant d'onglet.
        vm.OngletCle = "general";
        Assert.False(vm.BarreReglesVisible);
        Assert.True(vm.ADesChangementsNonEnregistres);
    }

    [Fact]
    public async Task Le_message_de_sortie_cite_les_deux_zones_quand_identite_et_regles_sont_modifiees()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        var (vm, _, _, _, _, _, _, _, _, _, _, _, _, _) = CreerViewModel();
        await AttendreAsync(() => !vm.General.EstEnCoursChargementIdentite);
        await vm.Academique.Regles.ChargerAsync();

        vm.General.Ville = "Zinder";
        vm.Academique.Regles.DelaiJustificationAbsenceJours = 33m;

        Assert.Contains("informations de l'établissement et les règles académiques", vm.MessageAvantDeQuitter);
    }

    [Fact]
    public async Task Apres_un_enregistrement_des_regles_la_barre_reste_le_temps_de_confirmer_puis_se_retire_a_la_saisie_suivante()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        var (vm, _, _, _, _, _, _, _, _, _, _, _, _, _) = CreerViewModel();
        await vm.Academique.Regles.ChargerAsync();
        vm.OngletCle = "academique";
        vm.Academique.SelectionnerSectionCommand.Execute("regles");
        vm.Academique.Regles.DelaiJustificationAbsenceJours = 33m;

        await vm.Academique.Regles.EnregistrerReglesCommand.ExecuteAsync(null);

        Assert.False(vm.ADesChangementsNonEnregistres);
        Assert.True(vm.BarreReglesVisible);
        Assert.NotNull(vm.Academique.Regles.MessageSucces);

        vm.Academique.Regles.DelaiJustificationAbsenceJours = 34m;
        Assert.Null(vm.Academique.Regles.MessageSucces);
        Assert.True(vm.BarreReglesVisible);
    }

    // ---------- Refonte de l'onglet Identité (RAPPORT.md §93) : l'écran Paramètres réalisé dans son ensemble ----------

    private static Window RealiserParametres(ParametresView vue, double largeur = 1400, double hauteur = 1000)
    {
        var fenetre = new Window { Width = largeur, Height = hauteur, Content = vue };
        fenetre.Show();
        RemesurerParametres(fenetre);
        return fenetre;
    }

    private static void RemesurerParametres(Window fenetre)
    {
        // UpdateLayout() exécute les invalidations en attente (un Measure() manuel est ignoré tant que la fenêtre se croit à jour).
        for (var i = 0; i < 2; i++)
        {
            fenetre.UpdateLayout();
        }
    }

    [Fact]
    public async Task La_barre_d_enregistrement_et_le_garde_de_sortie_suivent_les_modifications_de_l_onglet_Identite()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        var (vm, _, _, _, _, _, _, _, _, _, _, _, _, _) = CreerViewModel();
        await AttendreAsync(() => !vm.General.EstEnCoursChargementIdentite);

        Assert.False(vm.ADesChangementsNonEnregistres);
        Assert.False(vm.BarreIdentiteVisible);

        vm.General.Ville = "Zinder";
        Assert.True(vm.ADesChangementsNonEnregistres);
        Assert.True(vm.BarreIdentiteVisible);
        Assert.Contains("seront perdues", vm.MessageAvantDeQuitter);

        // La barre ne concerne que l'onglet Identité : sur un autre onglet elle disparaît, mais le garde de sortie reste actif.
        vm.OngletCle = "academique";
        Assert.False(vm.BarreIdentiteVisible);
        Assert.True(vm.ADesChangementsNonEnregistres);
    }

    /// <summary>§230 : l'onglet Carte scolaire partage le formulaire de l'Identité (même barre d'enregistrement) ; « Modifier dans Identité » y
    /// ramène.</summary>
    [Fact]
    public async Task L_onglet_Carte_scolaire_partage_la_barre_de_l_Identite_et_ramene_a_l_Identite()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        var (vm, _, _, _, _, _, _, _, _, _, _, _, _, _) = CreerViewModel();
        await AttendreAsync(() => !vm.General.EstEnCoursChargementIdentite);

        vm.SelectionnerOngletCommand.Execute("carte");
        Assert.True(vm.OngletEstCarte);
        Assert.True(vm.OngletVisibleCarte);
        Assert.False(vm.BarreIdentiteVisible);

        vm.General.ChoisirTeinteCommand.Execute("bordeaux");
        Assert.True(vm.BarreIdentiteVisible);

        vm.General.ModifierDansIdentiteCommand.Execute(null);
        Assert.True(vm.OngletEstGeneral);
        Assert.True(vm.BarreIdentiteVisible);
    }

    [Fact]
    public async Task Apres_un_enregistrement_reussi_la_barre_reste_le_temps_de_confirmer_puis_se_retire_a_la_saisie_suivante()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        var (vm, _, _, _, _, _, _, _, _, _, _, _, _, _) = CreerViewModel();
        await AttendreAsync(() => !vm.General.EstEnCoursChargementIdentite);
        vm.General.Ville = "Zinder";

        await vm.General.EnregistrerIdentiteCommand.ExecuteAsync(null);

        Assert.False(vm.ADesChangementsNonEnregistres);
        Assert.True(vm.BarreIdentiteVisible);
        Assert.NotNull(vm.General.MessageSuccesIdentite);

        vm.General.Ville = "Agadez";
        Assert.True(vm.BarreIdentiteVisible);
        Assert.Null(vm.General.MessageSuccesIdentite);
    }

    [Fact]
    public async Task Le_sous_titre_reprend_le_nom_enregistre_et_plus_un_nom_code_en_dur()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        var (vm, etab, _, _, _, _, _, _, _, _, _, _, _, _) = CreerViewModel();
        etab.Etablissement = etab.Etablissement with { Nom = "Lycée Les Cocotiers" };

        await vm.General.ChargerEtablissementAsync();

        Assert.StartsWith("Lycée Les Cocotiers · les réglages ci-dessous", vm.SousTitre);
    }

    [AvaloniaFact]
    public async Task L_ecran_realise_affiche_le_vrai_nom_dans_son_sous_titre_et_les_deux_vues_de_l_onglet_Identite()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        var (vm, etab, _, _, _, _, _, _, _, _, _, _, _, _) = CreerViewModel();
        etab.Etablissement = etab.Etablissement with { Nom = "Lycée Les Cocotiers" };
        await vm.General.ChargerEtablissementAsync();

        var vue = new ParametresView { DataContext = vm };
        var fenetre = RealiserParametres(vue);
        try
        {
            var textes = vue.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text).ToList();
            Assert.Contains(textes, t => t != null && t.StartsWith("Lycée Les Cocotiers ·"));
            Assert.DoesNotContain(textes, t => t != null && t.Contains("Le Sahel ·"));

            Assert.Single(vue.GetVisualDescendants().OfType<ParametresIdentiteView>());
            Assert.Single(vue.GetVisualDescendants().OfType<ParametresDecisionsView>());
            Assert.Contains("Décisions définitives", textes);
        }
        finally { fenetre.Close(); }
    }

    /// <summary>§230 : le bouton « Carte scolaire » de la navigation ouvre l'onglet, et la barre d'enregistrement de l'Identité y apparaît dès qu'on
    /// change la couleur. Capture de la page entière dans CAPTURES_PARAMETRES si la variable est posée.</summary>
    [AvaloniaTheory]
    [InlineData(1440, 1000)]
    [InlineData(1100, 1500)]
    public async Task L_onglet_Carte_scolaire_s_ouvre_depuis_la_navigation_et_garde_la_barre_d_enregistrement(double largeur, double hauteur)
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        var (vm, etab, _, _, _, _, _, _, _, _, _, _, _, _) = CreerViewModel();
        etab.Etablissement = etab.Etablissement with
        {
            IntituleEtat = "République du Niger", DeviseNationale = "Fraternité – Travail – Progrès",
            MinistereGeneral = "Ministère de l'Éducation Nationale", DirectionRegionale = "D.R.E.S / Niamey", LogoUrl = LogosDeTest.Ecusson(),
        };
        await vm.General.ChargerEtablissementAsync();
        var vue = new ParametresView { DataContext = vm };
        var fenetre = RealiserParametres(vue, largeur, hauteur);
        try
        {
            // Académique › Carte scolaire (2026-12-21) : plus d'onglet principal, le sous-onglet est entre Types d'évaluation et Bulletins.
            Assert.DoesNotContain(vue.GetVisualDescendants().OfType<Button>(),
                b => ReferenceEquals(b.Command, vm.SelectionnerOngletCommand) && Equals(b.CommandParameter, "carte"));
            vm.SelectionnerOngletCommand.Execute("academique");
            RemesurerParametres(fenetre);
            var sousOnglets = vue.GetVisualDescendants().OfType<Button>().Where(b => b.Classes.Contains("sous-onglet"))
                .Select(b => b.CommandParameter as string).ToList();
            Assert.Equal(sousOnglets.IndexOf("evaluations") + 1, sousOnglets.IndexOf("carte"));
            Assert.Equal(sousOnglets.IndexOf("carte") + 1, sousOnglets.IndexOf("bulletins"));
            var bouton = vue.GetVisualDescendants().OfType<Button>()
                .First(b => Equals(b.CommandParameter, "carte") && b.IsEffectivelyVisible);
            bouton.Command!.Execute(bouton.CommandParameter);
            vm.General.ChoisirTeinteCommand.Execute("bleu-nuit");
            RemesurerParametres(fenetre);

            var onglet = Assert.Single(vue.GetVisualDescendants().OfType<ParametresCarteScolaireView>());
            Assert.True(onglet.IsEffectivelyVisible);
            Assert.False(Assert.Single(vue.GetVisualDescendants().OfType<ParametresIdentiteView>()).IsEffectivelyVisible);
            var enregistrer = vue.GetVisualDescendants().OfType<Button>().Single(b => ReferenceEquals(b.Command, vm.General.EnregistrerIdentiteCommand));
            Assert.True(enregistrer.IsEffectivelyVisible && enregistrer.IsEffectivelyEnabled);
            Assert.Null(vm.General.RefusApercu);
            Assert.True(vm.General.CarteApercu!.AUnLogoEnTete);

            var dossier = Environment.GetEnvironmentVariable("CAPTURES_PARAMETRES");
            if (!string.IsNullOrEmpty(dossier))
            {
                System.IO.Directory.CreateDirectory(dossier);
                fenetre.CaptureRenderedFrame()!.Save(System.IO.Path.Combine(dossier, $"parametres-carte-scolaire-{largeur:0}.png"));
            }
        }
        finally { fenetre.Close(); }
    }

    [AvaloniaFact]
    public async Task La_barre_d_enregistrement_apparait_avec_les_modifications_et_ses_boutons_sont_relies_aux_bonnes_commandes()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        var (vm, _, _, _, _, _, _, _, _, _, _, _, _, _) = CreerViewModel();
        await AttendreAsync(() => !vm.General.EstEnCoursChargementIdentite);
        var vue = new ParametresView { DataContext = vm };
        var fenetre = RealiserParametres(vue);
        try
        {
            // Sélection PAR COMMANDE : d'autres onglets ont aussi un bouton « Enregistrer », mais pas celle-ci.
            var enregistrer = vue.GetVisualDescendants().OfType<Button>().Single(b => ReferenceEquals(b.Command, vm.General.EnregistrerIdentiteCommand));
            var annuler = vue.GetVisualDescendants().OfType<Button>().Single(b => ReferenceEquals(b.Command, vm.General.AnnulerModificationsCommand));
            Assert.Equal("Enregistrer", enregistrer.Content);
            Assert.Equal("Annuler les modifications", annuler.Content);
            Assert.False(enregistrer.IsEffectivelyVisible);

            vm.General.Ville = "Zinder";
            RemesurerParametres(fenetre);
            Assert.True(enregistrer.IsEffectivelyVisible);
            Assert.True(enregistrer.IsEffectivelyEnabled);
            Assert.True(annuler.IsEffectivelyVisible);
            Assert.Contains(vue.GetVisualDescendants().OfType<TextBlock>(), t => t.IsEffectivelyVisible && t.Text == "Vous avez des modifications non enregistrées.");

            await vm.General.EnregistrerIdentiteCommand.ExecuteAsync(null);
            RemesurerParametres(fenetre);
            Assert.False(enregistrer.IsEffectivelyVisible);
            Assert.Contains(vue.GetVisualDescendants().OfType<TextBlock>(), t => t.IsEffectivelyVisible && t.Text != null && t.Text.StartsWith("Les informations de l'établissement ont été enregistrées."));
            Assert.DoesNotContain(vue.GetVisualDescendants().OfType<TextBlock>(), t => t.IsEffectivelyVisible && t.Text == "Vous avez des modifications non enregistrées.");
        }
        finally { fenetre.Close(); }
    }

    [AvaloniaFact]
    public async Task La_navigation_laterale_devient_une_barre_horizontale_sur_un_ecran_compact()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        var (vm, _, _, _, _, _, _, _, _, _, _, _, _, _) = CreerViewModel();
        await AttendreAsync(() => !vm.General.EstEnCoursChargementIdentite);
        var vue = new ParametresView { DataContext = vm };
        var fenetre = RealiserParametres(vue);
        try
        {
            // Écran large : la barre compacte est masquée (son gabarit n'est même pas appliqué tant qu'elle est invisible).
            Assert.False(vm.EstCompact);
            Assert.True(vm.EstLarge);

            vm.EstCompact = true;
            RemesurerParametres(fenetre);

            // Barre compacte = Buttons dont le contenu est un simple texte ; la navigation latérale a des Buttons à contenu riche.
            var compacts = vue.GetVisualDescendants().OfType<Button>()
                .Where(b => b.Content as string is "Identité" or "Académique" or "Frais de scolarité" or "Compte et sécurité" or "Apparence").ToList();
            Assert.Equal(5, compacts.Count);
            Assert.False(vm.EstLarge);
            Assert.All(compacts, b => Assert.True(b.IsEffectivelyVisible));

            // Retour à un écran large : la barre compacte disparaît.
            vm.EstCompact = false;
            RemesurerParametres(fenetre);
            Assert.All(compacts, b => Assert.False(b.IsEffectivelyVisible));
            vm.EstCompact = true;
            RemesurerParametres(fenetre);

            // Chaque bouton compact navigue réellement vers son onglet.
            compacts.Single(b => b.Content as string == "Frais de scolarité").Command!.Execute("frais");
            Assert.True(vm.OngletEstFrais);
        }
        finally { fenetre.Close(); }
    }

    [AvaloniaFact]
    public async Task Une_fenetre_etroite_bascule_la_page_en_mise_en_page_compacte_d_apres_sa_largeur_reelle()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        var (vm, _, _, _, _, _, _, _, _, _, _, _, _, _) = CreerViewModel();
        await AttendreAsync(() => !vm.General.EstEnCoursChargementIdentite);
        var vue = new ParametresView { DataContext = vm };
        var fenetre = RealiserParametres(vue, 600, 900);
        try
        {
            Assert.True(vm.EstCompact, "Une fenêtre de 600 px de large doit passer en mise en page compacte (seuil : 760 px).");
            Assert.False(vm.EstLarge);
        }
        finally { fenetre.Close(); }
    }

    [AvaloniaFact]
    public async Task Une_fenetre_large_garde_la_navigation_laterale()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        var (vm, _, _, _, _, _, _, _, _, _, _, _, _, _) = CreerViewModel();
        await AttendreAsync(() => !vm.General.EstEnCoursChargementIdentite);
        var vue = new ParametresView { DataContext = vm };
        var fenetre = RealiserParametres(vue, 1400, 900);
        try
        {
            Assert.False(vm.EstCompact);
            Assert.True(vm.EstLarge);
        }
        finally { fenetre.Close(); }
    }
}
