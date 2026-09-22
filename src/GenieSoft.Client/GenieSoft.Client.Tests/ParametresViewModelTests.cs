using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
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
public class ParametresViewModelTests
{
    private static readonly Guid IdTypeFrais = Guid.NewGuid();
    private static readonly Guid IdPeriodeFrais = Guid.NewGuid();
    private static readonly Guid IdTypeFiliere = Guid.NewGuid();

    private sealed class FakeEtablissementRepository : IEtablissementRepository
    {
        public EtablissementApiDto Etablissement { get; set; } = new(
            Guid.NewGuid(), "Complexe Scolaire Le Sahel", SecteurApi.Prive, "Niamey", null, "+22790000000", "contact@sahel.ne",
            null, "Amadou Sahel", "Directeur", "AG-2026-001", 10m, 5, 60, true, true);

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

    private sealed class FakeUtilisateurRepository : IUtilisateurRepository
    {
        public ChangerMotDePasseApiRequest? DerniereDemande { get; private set; }
        public Exception? Echec { get; set; }

        public Task<IReadOnlyList<UtilisateurApiDto>> ObtenirUtilisateursAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<Guid> CreerUtilisateurAsync(CreerUtilisateurApiRequest requete, CancellationToken ct) => throw new NotSupportedException();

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
    }

    private sealed class FakePeriodeFraisRepository : IPeriodeFraisRepository
    {
        public Task<IReadOnlyList<PeriodeFraisApiDto>> ObtenirPeriodesFraisAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<PeriodeFraisApiDto>>([new PeriodeFraisApiDto(IdPeriodeFrais, "ANNUEL", "Annuel", true, null)]);
        public Task<Guid> CreerPeriodeFraisAsync(CreerPeriodeFraisApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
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
    }

    private static (ParametresViewModel vm, FakeEtablissementRepository etab, FakeTypeEnseignementRepository typesEns,
        FakeTypeFiliereRepository typesFil, FakeFiliereRepository filieres, FakeGrilleTarifaireRepository grilles,
        FakeAnneeScolaireRepository annees, FakePeriodeNotationRepository periodes, FakeNiveauClasseRepository niveaux,
        FakeTypeEvaluationRepository typesEval, FakeUtilisateurRepository utilisateurs, FakeAppareilRepository appareils) CreerViewModel()
    {
        var etab = new FakeEtablissementRepository();
        var typesEns = new FakeTypeEnseignementRepository();
        var typesFil = new FakeTypeFiliereRepository();
        var filieres = new FakeFiliereRepository();
        var grilles = new FakeGrilleTarifaireRepository();
        var annees = new FakeAnneeScolaireRepository();
        var periodes = new FakePeriodeNotationRepository();
        var niveaux = new FakeNiveauClasseRepository();
        var typesEval = new FakeTypeEvaluationRepository();
        var utilisateurs = new FakeUtilisateurRepository();
        var appareils = new FakeAppareilRepository();

        var vm = new ParametresViewModel(
            etab, typesEns, typesFil, filieres, new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), grilles,
            annees, periodes, niveaux, typesEval, utilisateurs, appareils);

        return (vm, etab, typesEns, typesFil, filieres, grilles, annees, periodes, niveaux, typesEval, utilisateurs, appareils);
    }

    private static async Task AttendreAsync(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++) await Task.Delay(10);
    }

    [Fact]
    public async Task Constructeur_charge_lidentite_reelle_et_le_secteur_en_lecture_seule()
    {
        var (vm, _, _, _, _, _, _, _, _, _, _, _) = CreerViewModel();
        await AttendreAsync(() => vm.NomEtablissement.Length > 0);

        Assert.Equal("Complexe Scolaire Le Sahel", vm.NomEtablissement);
        Assert.Equal("AG-2026-001", vm.NumeroAgrement);
        Assert.False(vm.SecteurEstPublic);
        Assert.Equal("Privé", vm.SecteurLibelle);
    }

    [Fact]
    public async Task EnregistrerIdentiteAsync_transmet_les_champs_modifies()
    {
        var (vm, etab, _, _, _, _, _, _, _, _, _, _) = CreerViewModel();
        await AttendreAsync(() => vm.NomEtablissement.Length > 0);

        vm.NomEtablissement = "CS Le Sahel — Site Niamey";
        await vm.EnregistrerIdentiteCommand.ExecuteAsync(null);

        Assert.NotNull(etab.DerniereModification);
        Assert.Equal("CS Le Sahel — Site Niamey", etab.DerniereModification!.Nom);
        Assert.Equal("AG-2026-001", etab.DerniereModification.NumeroAgrement);
        Assert.Equal("Identité enregistrée.", vm.MessageIdentite);
    }

    [Fact]
    public async Task ActiverTypeGeneral_active_reellement_puis_devient_non_reactivable()
    {
        var (vm, _, typesEns, _, _, _, _, _, _, _, _, _) = CreerViewModel();
        await AttendreAsync(() => true);

        await vm.ActiverTypeGeneralCommand.ExecuteAsync(null);

        Assert.True(vm.TypeGeneralActif);
        Assert.Null(vm.ErreurTypeEnseignement);

        // Deuxième appel : no-op côté ViewModel (garde locale), le repo réel
        // (EtablissementTypeEnseignementActif) refuserait de toute façon un
        // doublon — cohérent avec ActiverCycleHandler côté serveur.
        typesEns.EchouerActivation = true;
        await vm.ActiverTypeGeneralCommand.ExecuteAsync(null);
        Assert.Null(vm.ErreurTypeEnseignement);
    }

    [Fact]
    public async Task AjouterFiliereAsync_refuse_si_aucun_type_de_filiere_nexiste()
    {
        var (vm, _, _, _, filieres, _, _, _, _, _, _, _) = CreerViewModel();
        await AttendreAsync(() => true);
        vm.NouvelleFiliereNom = "Électricité";

        await vm.AjouterFiliereCommand.ExecuteAsync(null);

        Assert.Equal("Ajoutez d'abord un type de filière.", vm.ErreurFiliere);
        Assert.Empty(filieres.Filieres);
    }

    [Fact]
    public async Task AjouterTypeFiliere_puis_AjouterFiliere_reussissent()
    {
        var (vm, _, _, typesFil, filieres, _, _, _, _, _, _, _) = CreerViewModel();
        await AttendreAsync(() => true);

        vm.NouveauTypeFiliereCode = "CFPT";
        vm.NouveauTypeFiliereNom = "Formation professionnelle courte";
        await vm.AjouterTypeFiliereCommand.ExecuteAsync(null);

        Assert.Single(vm.TypesFilieres);
        Assert.NotNull(vm.TypeFiliereSelectionne);

        vm.NouvelleFiliereNom = "Électricité";
        await vm.AjouterFiliereCommand.ExecuteAsync(null);

        Assert.Single(filieres.Filieres);
        Assert.Equal("Électricité", filieres.Filieres[0].Nom);
        Assert.Null(vm.ErreurFiliere);
    }

    [Fact]
    public async Task AjouterGrilleTarifaireAsync_refuse_un_montant_non_positif()
    {
        var (vm, _, _, _, _, grilles, _, _, _, _, _, _) = CreerViewModel();
        await AttendreAsync(() => vm.TypesFraisDisponibles.Count > 0 && vm.PeriodesFraisDisponibles.Count > 0);
        vm.NouvelleGrilleMontant = 0;

        await vm.AjouterGrilleTarifaireCommand.ExecuteAsync(null);

        Assert.Equal("Le montant doit être strictement positif.", vm.ErreurGrilleTarifaire);
        Assert.Empty(grilles.Grilles);
    }

    [Fact]
    public async Task AjouterGrilleTarifaireAsync_reussit_et_projette_la_ligne_affichee()
    {
        var (vm, _, _, _, _, grilles, _, _, _, _, _, _) = CreerViewModel();
        await AttendreAsync(() => vm.TypesFraisDisponibles.Count > 0 && vm.PeriodesFraisDisponibles.Count > 0);
        vm.NouvelleGrilleMontant = 25000m;

        await vm.AjouterGrilleTarifaireCommand.ExecuteAsync(null);

        Assert.Single(grilles.Grilles);
        Assert.Single(vm.GrillesTarifaires);
        var ligne = vm.GrillesTarifaires[0];
        Assert.Contains("Scolarité", ligne.Nom);
        Assert.Contains("Annuel", ligne.Nom);
        Assert.Equal("Public", ligne.Secteur);
        Assert.Equal(["Général"], ligne.TypesEnseignement);
        Assert.Null(vm.ErreurGrilleTarifaire);
    }

    [Fact]
    public async Task EnregistrerParametresAcademiquesAsync_transmet_les_valeurs_reelles()
    {
        var (vm, etab, _, _, _, _, _, _, _, _, _, _) = CreerViewModel();
        await AttendreAsync(() => vm.NomEtablissement.Length > 0);

        vm.SeuilMoyennePassage = 12m;
        vm.DelaiJustificationAbsenceJours = 3;
        vm.CapaciteMaxClasse = 50;
        vm.BlocageBulletinImpaye = false;
        vm.DefinirMatriculeManuelCommand.Execute(null);

        await vm.EnregistrerParametresAcademiquesCommand.ExecuteAsync(null);

        Assert.NotNull(etab.DerniereModificationAcademique);
        Assert.Equal(12m, etab.DerniereModificationAcademique!.SeuilMoyennePassage);
        Assert.Equal(3, etab.DerniereModificationAcademique.DelaiJustificationAbsenceJours);
        Assert.Equal(50, etab.DerniereModificationAcademique.CapaciteMaxClasse);
        Assert.False(etab.DerniereModificationAcademique.BlocageBulletinSiImpaye);
        Assert.False(etab.DerniereModificationAcademique.GenerationMatriculeAutomatique);
        Assert.Equal("Paramètres enregistrés.", vm.MessageParametresAcademiques);
    }

    [Fact]
    public async Task AjouterNiveauClasseAsync_ajoute_le_niveau_dans_le_bon_cycle()
    {
        var (vm, _, _, _, _, _, _, _, niveaux, _, _, _) = CreerViewModel();
        await AttendreAsync(() => true);

        vm.NouveauNiveauNom = "6ème";
        vm.DefinirNouveauNiveauCycleCollegeCommand.Execute(null);
        await vm.AjouterNiveauClasseCommand.ExecuteAsync(null);

        Assert.Single(niveaux.Niveaux);
        Assert.Single(vm.NiveauxCollege);
        Assert.Empty(vm.NiveauxPrimaire);
        Assert.Equal("6ème", vm.NiveauxCollege[0].Nom);
    }

    [Fact]
    public async Task AjouterTypeEvaluationAsync_refuse_un_code_vide()
    {
        var (vm, _, _, _, _, _, _, _, _, typesEval, _, _) = CreerViewModel();
        await AttendreAsync(() => true);
        vm.NouveauTypeEvaluationLibelle = "Travaux pratiques";

        await vm.AjouterTypeEvaluationCommand.ExecuteAsync(null);

        Assert.Equal("Le code est obligatoire (ex. « TP »).", vm.ErreurTypeEvaluation);
        Assert.Empty(typesEval.Types);
    }

    [Fact]
    public async Task AjouterAnneeScolaireAsync_puis_AjouterTrimestreAsync_reussissent()
    {
        var (vm, _, _, _, _, _, annees, periodes, _, _, _, _) = CreerViewModel();
        await AttendreAsync(() => true);

        vm.NouvelleAnneeLibelle = "2027-2028";
        vm.NouvelleAnneeDebut = new DateTimeOffset(2027, 10, 1, 0, 0, 0, TimeSpan.Zero);
        vm.NouvelleAnneeFin = new DateTimeOffset(2028, 6, 30, 0, 0, 0, TimeSpan.Zero);
        await vm.AjouterAnneeScolaireCommand.ExecuteAsync(null);

        Assert.Single(annees.Annees);
        Assert.NotNull(vm.AnneeScolaireSelectionnee);
        Assert.Equal("2027-2028", vm.AnneeScolaireSelectionnee!.Libelle);

        vm.NouveauTrimestreNom = "Trimestre 1";
        vm.NouveauTrimestreDebut = new DateTimeOffset(2027, 10, 1, 0, 0, 0, TimeSpan.Zero);
        vm.NouveauTrimestreFin = new DateTimeOffset(2027, 12, 20, 0, 0, 0, TimeSpan.Zero);
        await vm.AjouterTrimestreCommand.ExecuteAsync(null);

        Assert.Single(periodes.Periodes);
        Assert.Single(vm.PeriodesNotation);
        Assert.Null(vm.ErreurTrimestre);
    }

    [Fact]
    public async Task AjouterTrimestreAsync_refuse_un_chevauchement()
    {
        var (vm, _, _, _, _, _, _, _, _, _, _, _) = CreerViewModel();
        await AttendreAsync(() => true);

        vm.NouvelleAnneeLibelle = "2027-2028";
        vm.NouvelleAnneeDebut = new DateTimeOffset(2027, 10, 1, 0, 0, 0, TimeSpan.Zero);
        vm.NouvelleAnneeFin = new DateTimeOffset(2028, 6, 30, 0, 0, 0, TimeSpan.Zero);
        await vm.AjouterAnneeScolaireCommand.ExecuteAsync(null);

        vm.NouveauTrimestreNom = "Trimestre 1";
        vm.NouveauTrimestreDebut = new DateTimeOffset(2027, 10, 1, 0, 0, 0, TimeSpan.Zero);
        vm.NouveauTrimestreFin = new DateTimeOffset(2027, 12, 20, 0, 0, 0, TimeSpan.Zero);
        await vm.AjouterTrimestreCommand.ExecuteAsync(null);

        vm.NouveauTrimestreNom = "Trimestre 2";
        vm.NouveauTrimestreDebut = new DateTimeOffset(2027, 12, 1, 0, 0, 0, TimeSpan.Zero);
        vm.NouveauTrimestreFin = new DateTimeOffset(2028, 3, 1, 0, 0, 0, TimeSpan.Zero);
        await vm.AjouterTrimestreCommand.ExecuteAsync(null);

        Assert.Equal("Cette période chevauche un trimestre déjà créé pour cette année scolaire.", vm.ErreurTrimestre);
    }

    [Fact]
    public async Task ChangerMotDePasseAsync_refuse_un_mot_de_passe_trop_court()
    {
        var (vm, _, _, _, _, _, _, _, _, _, utilisateurs, _) = CreerViewModel();
        await AttendreAsync(() => true);
        vm.MotDePasseActuel = "ancien-mdp";
        vm.NouveauMotDePasse = "court";
        vm.ConfirmationNouveauMotDePasse = "court";

        await vm.ChangerMotDePasseCommand.ExecuteAsync(null);

        Assert.Equal("Le nouveau mot de passe doit contenir au moins 12 caractères.", vm.NouveauMotDePasseErreur);
        Assert.Null(utilisateurs.DerniereDemande);
    }

    [Fact]
    public async Task ChangerMotDePasseAsync_reussit_et_vide_les_champs()
    {
        var (vm, _, _, _, _, _, _, _, _, _, utilisateurs, _) = CreerViewModel();
        await AttendreAsync(() => true);
        vm.MotDePasseActuel = "ancien-mdp";
        vm.NouveauMotDePasse = "NouveauMotDePasseSolide123!";
        vm.ConfirmationNouveauMotDePasse = "NouveauMotDePasseSolide123!";

        await vm.ChangerMotDePasseCommand.ExecuteAsync(null);

        Assert.NotNull(utilisateurs.DerniereDemande);
        Assert.Equal("Mot de passe mis à jour.", vm.MessageMotDePasse);
        Assert.Equal(string.Empty, vm.MotDePasseActuel);
        Assert.Equal(string.Empty, vm.NouveauMotDePasse);
    }

    [Fact]
    public async Task Constructeur_charge_les_postes_synchronises()
    {
        var (vm, _, _, _, _, _, _, _, _, _, _, _) = CreerViewModel();
        await AttendreAsync(() => vm.PostesSynchronises.Count > 0);

        Assert.Single(vm.PostesSynchronises);
        Assert.Equal("Tablette Secrétariat", vm.PostesSynchronises[0].NomAppareil);
    }

    [Fact]
    public void VoirJournalAudit_demande_la_navigation_vers_lecran_journal_audit()
    {
        var (vm, _, _, _, _, _, _, _, _, _, _, _) = CreerViewModel();

        string? cible = null;
        vm.NavigationDemandee += (_, cle) => cible = cle;
        vm.VoirJournalAuditCommand.Execute(null);

        Assert.Equal("journal-audit", cible);
    }

    [Fact]
    public void SelectionnerThemeSombre_met_a_jour_les_proprietes_derivees()
    {
        var (vm, _, _, _, _, _, _, _, _, _, _, _) = CreerViewModel();

        vm.SelectionnerThemeSombreCommand.Execute(null);

        Assert.True(vm.ThemeEstSombre);
        Assert.False(vm.ThemeEstClair);
        Assert.False(vm.ThemeEstSysteme);
    }

    /// <summary>Même préoccupation que ElevesListeViewFlyoutTests (Fix 7) :
    /// les menus "…" ajoutés le 2026-09-21 (refonte Paramètres) relient leurs
    /// Command via <c>((vm:ParametresViewModel)DataContext).XCommand,
    /// ElementName=RacineParametres</c> depuis l'intérieur d'un Button.Flyout
    /// — donc, une fois ouvert, dans un Popup séparé de l'arbre visuel de
    /// ParametresView. La compilation XAML ne garantit jamais que la
    /// résolution de NameScope à l'exécution retrouve l'élément nommé depuis
    /// ce Popup ; ce test ouvre RÉELLEMENT un Flyout (celui du niveau
    /// scolaire "6ème") et vérifie que son bouton "Modifier" expose bien la
    /// même instance que ParametresViewModel.ModifierNiveauClasseCommand — la
    /// même syntaxe étant réutilisée à l'identique pour les 7 autres menus
    /// de cet écran, une résolution réussie ici vaut pour tous.</summary>
    [AvaloniaFact]
    public async Task LeMenuDUnNiveauScolaireResoutSaCommandeViaElementName()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());

        var (vm, _, _, _, _, _, _, _, niveaux, _, _, _) = CreerViewModel();
        vm.OngletCle = "academique";
        vm.NouveauNiveauNom = "6ème";
        await vm.AjouterNiveauClasseCommand.ExecuteAsync(null);
        Assert.Single(vm.NiveauxCollege);

        var vue = new ParametresView { DataContext = vm };
        var fenetre = new Window { Width = 1400, Height = 1000, Content = vue };
        fenetre.Show();
        fenetre.Measure(new Size(1400, 1000));
        fenetre.Arrange(new Rect(0, 0, 1400, 1000));

        var boutonNiveau = vue.GetVisualDescendants()
            .OfType<Button>()
            .FirstOrDefault(b => b.Flyout is Flyout && b.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "6ème"));
        Assert.True(boutonNiveau is not null, "Aucun bouton \"6ème\" avec Flyout trouvé dans la vue réalisée.");

        var flyout = (Flyout)boutonNiveau!.Flyout!;
        flyout.ShowAt(boutonNiveau);

        var contenuFlyout = flyout.Content as Control;
        Assert.NotNull(contenuFlyout);

        var texteModifier = contenuFlyout!.GetVisualDescendants()
            .OfType<TextBlock>()
            .FirstOrDefault(t => t.Text == "Modifier");
        Assert.True(texteModifier is not null, "Aucun TextBlock \"Modifier\" trouvé dans le contenu ouvert du Flyout.");

        var boutonModifier = texteModifier!.GetVisualAncestors().OfType<Button>().FirstOrDefault();
        Assert.True(boutonModifier is not null, "Le TextBlock \"Modifier\" n'est enveloppé par aucun Button ancêtre.");

        Assert.NotNull(boutonModifier!.Command);
        Assert.Same(vm.ModifierNiveauClasseCommand, boutonModifier.Command);
    }
}
