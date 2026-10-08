using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Parametres;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre ParametresAcademiqueViewModel, extrait de ParametresViewModel le
/// 2026-09-28 (découpage progressif, voir RAPPORT.md) — mêmes cas que
/// l'ancien ParametresViewModelTests, ViewModel testé directement plutôt
/// qu'à travers la coquille.
/// </summary>
public class ParametresAcademiqueViewModelTests
{
    private sealed class FakeEtablissementRepository : IEtablissementRepository
    {
        public EtablissementApiDto Etablissement { get; set; } = new(
            Guid.NewGuid(), "Complexe Scolaire Le Sahel", SecteurApi.Prive, "Niamey", null, "+22790000000", "contact@sahel.ne",
            null, "Amadou Sahel", "Directeur", "AG-2026-001", 10m, 5, 60, true, true);

        public ModifierParametresAcademiquesEtablissementApiRequest? DerniereModificationAcademique { get; private set; }

        public Task<EtablissementApiDto> ObtenirEtablissementAsync(CancellationToken ct) => Task.FromResult(Etablissement);

        public Task ModifierIdentiteAsync(ModifierIdentiteEtablissementApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException();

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
            => throw new NotSupportedException();

        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct)
            => throw new NotSupportedException();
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
            => throw new NotSupportedException();

        public Task ArchiverPeriodeNotationAsync(Guid periodeNotationId, CancellationToken ct)
            => throw new NotSupportedException();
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
            => throw new NotSupportedException();

        public Task ArchiverNiveauClasseAsync(Guid niveauClasseId, CancellationToken ct)
            => throw new NotSupportedException();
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
            => throw new NotSupportedException();

        public Task ArchiverTypeEvaluationAsync(Guid typeEvaluationId, CancellationToken ct)
            => throw new NotSupportedException();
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
            => throw new NotSupportedException();

        public Task ArchiverFiliereAsync(Guid filiereId, CancellationToken ct)
            => throw new NotSupportedException();
    }

    private sealed class FakeStatutEleveRepository : IStatutEleveRepository
    {
        public List<StatutEleveApiDto> Statuts { get; } = [];
        public Exception? EchecCreation { get; set; }

        public Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEleveApiDto>>(Statuts.ToList());

        public Task<Guid> CreerStatutEleveAsync(CreerStatutEleveApiRequest requete, CancellationToken ct)
        {
            if (EchecCreation is not null) throw EchecCreation;
            var dto = new StatutEleveApiDto(Guid.NewGuid(), requete.Code, requete.Libelle, Systeme: false, requete.CompteCommeActif);
            Statuts.Add(dto);
            return Task.FromResult(dto.Id);
        }
    }

    private sealed class FakeStatutEnseignantRepository : IStatutEnseignantRepository
    {
        public List<StatutEnseignantApiDto> Statuts { get; } = [];
        public Exception? EchecCreation { get; set; }

        public Task<IReadOnlyList<StatutEnseignantApiDto>> ObtenirStatutsEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEnseignantApiDto>>(Statuts.ToList());

        public Task<Guid> CreerStatutEnseignantAsync(CreerStatutEnseignantApiRequest requete, CancellationToken ct)
        {
            if (EchecCreation is not null) throw EchecCreation;
            var dto = new StatutEnseignantApiDto(Guid.NewGuid(), requete.Code, requete.Libelle, Systeme: false);
            Statuts.Add(dto);
            return Task.FromResult(dto.Id);
        }
    }

    private static (ParametresAcademiqueViewModel vm, FakeEtablissementRepository etab, FakeAnneeScolaireRepository annees,
        FakePeriodeNotationRepository periodes, FakeNiveauClasseRepository niveaux, FakeTypeEvaluationRepository typesEval,
        FakeTypeFiliereRepository typesFil, FakeFiliereRepository filieres, FakeStatutEleveRepository statuts,
        FakeStatutEnseignantRepository statutsEns) CreerViewModel()
    {
        var etab = new FakeEtablissementRepository();
        var annees = new FakeAnneeScolaireRepository();
        var periodes = new FakePeriodeNotationRepository();
        var niveaux = new FakeNiveauClasseRepository();
        var typesEval = new FakeTypeEvaluationRepository();
        var typesFil = new FakeTypeFiliereRepository();
        var filieres = new FakeFiliereRepository();
        var statuts = new FakeStatutEleveRepository();
        var statutsEns = new FakeStatutEnseignantRepository();

        var vm = new ParametresAcademiqueViewModel(etab, annees, periodes, niveaux, typesEval, typesFil, filieres, statuts, statutsEns);

        return (vm, etab, annees, periodes, niveaux, typesEval, typesFil, filieres, statuts, statutsEns);
    }

    private static async Task AttendreAsync(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++) await Task.Delay(10);
    }

    [Fact]
    public async Task AjouterFiliereAsync_refuse_si_aucun_type_de_filiere_nexiste()
    {
        var (vm, _, _, _, _, _, _, filieres, _, _) = CreerViewModel();
        await AttendreAsync(() => true);
        vm.NouvelleFiliereNom = "Électricité";

        await vm.AjouterFiliereCommand.ExecuteAsync(null);

        Assert.Equal("Ajoutez d'abord un type de filière.", vm.NouvelleFiliereTypeErreur);
        Assert.Empty(filieres.Filieres);
    }

    [Fact]
    public async Task AjouterTypeFiliere_puis_AjouterFiliere_reussissent()
    {
        var (vm, _, _, _, _, _, _, filieres, _, _) = CreerViewModel();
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
        Assert.Equal("Filière « Électricité » créée.", vm.MessageSuccesFiliere);
    }

    [Fact]
    public async Task EnregistrerParametresAcademiquesAsync_transmet_les_valeurs_reelles()
    {
        // Seuil de démonstration (99m) distinct de la valeur par défaut de la
        // propriété observable (10m, qui coïncide avec la valeur seedée par
        // défaut du fake) : seul moyen fiable de détecter que le chargement
        // asynchrone du constructeur est terminé avant d'écraser les champs.
        // Posé AVANT la construction du ViewModel — ObtenirEtablissementAsync
        // est appelé dès le constructeur.
        var etab = new FakeEtablissementRepository();
        etab.Etablissement = etab.Etablissement with { SeuilMoyennePassage = 99m };
        var vm = new ParametresAcademiqueViewModel(
            etab, new FakeAnneeScolaireRepository(), new FakePeriodeNotationRepository(), new FakeNiveauClasseRepository(),
            new FakeTypeEvaluationRepository(), new FakeTypeFiliereRepository(), new FakeFiliereRepository(), new FakeStatutEleveRepository(),
            new FakeStatutEnseignantRepository());
        await AttendreAsync(() => vm.SeuilMoyennePassage == 99m);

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
        Assert.Equal("Paramètres enregistrés.", vm.MessageSuccesParametresAcademiques);
    }

    [Fact]
    public async Task AjouterNiveauClasseAsync_ajoute_le_niveau_dans_le_bon_cycle()
    {
        var (vm, _, _, _, niveaux, _, _, _, _, _) = CreerViewModel();
        await AttendreAsync(() => true);

        vm.NouveauNiveauNom = "6ème";
        vm.DefinirNouveauNiveauCycleCollegeCommand.Execute(null);
        await vm.AjouterNiveauClasseCommand.ExecuteAsync(null);

        Assert.Single(niveaux.Niveaux);
        Assert.Single(vm.NiveauxCollege);
        Assert.Empty(vm.NiveauxPrimaire);
        Assert.Equal("6ème", vm.NiveauxCollege[0].Nom);
    }

    /// <summary>RAPPORT.md §76 : avant ce correctif, le cycle Préscolaire
    /// n'avait aucune section ni aucun moyen de création dans cet écran — un
    /// niveau créé avec ce cycle restait invisible dans NiveauxPrescolaire.</summary>
    [Fact]
    public async Task AjouterNiveauClasseAsync_ajoute_le_niveau_dans_le_cycle_prescolaire()
    {
        var (vm, _, _, _, niveaux, _, _, _, _, _) = CreerViewModel();
        await AttendreAsync(() => true);

        vm.NouveauNiveauNom = "Grande section";
        vm.DefinirNouveauNiveauCyclePrescolaireCommand.Execute(null);
        await vm.AjouterNiveauClasseCommand.ExecuteAsync(null);

        Assert.Single(niveaux.Niveaux);
        Assert.Single(vm.NiveauxPrescolaire);
        Assert.Empty(vm.NiveauxPrimaire);
        Assert.Equal("Grande section", vm.NiveauxPrescolaire[0].Nom);
        Assert.Equal("Niveau « Grande section » créé.", vm.MessageSuccesNiveauClasse);
    }

    [Fact]
    public async Task AjouterTypeEvaluationAsync_refuse_un_code_vide()
    {
        var (vm, _, _, _, _, typesEval, _, _, _, _) = CreerViewModel();
        await AttendreAsync(() => true);
        vm.NouveauTypeEvaluationLibelle = "Travaux pratiques";

        await vm.AjouterTypeEvaluationCommand.ExecuteAsync(null);

        Assert.Equal("Le code est obligatoire (ex. « TP »).", vm.NouveauTypeEvaluationCodeErreur);
        Assert.Empty(typesEval.Types);
    }

    [Fact]
    public async Task AjouterAnneeScolaireAsync_puis_AjouterTrimestreAsync_reussissent()
    {
        var (vm, _, annees, periodes, _, _, _, _, _, _) = CreerViewModel();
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
        var (vm, _, _, _, _, _, _, _, _, _) = CreerViewModel();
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

        Assert.Equal("Cette période chevauche un trimestre déjà créé pour cette année scolaire.", vm.NouveauTrimestreFinErreur);
    }

    /// <summary>Couvre le nouvel écran "Statuts des élèves" (2026-10-02,
    /// RAPPORT.md §39.19), construit pour corriger un bug réel signalé par
    /// l'utilisateur : "Archiver"/"Réactiver" (ElevesListeViewModel)
    /// cherchent un statut adapté, mais aucune UI ne permettait jusqu'ici
    /// d'en créer un.</summary>
    [Fact]
    public async Task AjouterStatutEleveAsync_derive_le_code_du_libelle()
    {
        var (vm, _, _, _, _, _, _, _, statuts, _) = CreerViewModel();
        await AttendreAsync(() => true);

        vm.NouveauStatutLibelle = "Transféré à l'étranger";
        await vm.AjouterStatutEleveCommand.ExecuteAsync(null);

        var statut = Assert.Single(statuts.Statuts);
        Assert.Equal("TRANSFERE_A_L_ETRANGER", statut.Code);
        Assert.Equal("Transféré à l'étranger", statut.Libelle);
        Assert.False(statut.CompteCommeActif);
        Assert.Single(vm.StatutsEleves);
        Assert.Equal(string.Empty, vm.NouveauStatutLibelle);
        Assert.Null(vm.ErreurStatutEleve);
    }

    [Fact]
    public async Task AjouterStatutEleveAsync_respecte_la_case_CompteCommeActif()
    {
        var (vm, _, _, _, _, _, _, _, statuts, _) = CreerViewModel();
        await AttendreAsync(() => true);

        vm.NouveauStatutLibelle = "Admis";
        vm.NouveauStatutCompteCommeActif = true;
        await vm.AjouterStatutEleveCommand.ExecuteAsync(null);

        Assert.True(statuts.Statuts.Single().CompteCommeActif);
    }

    [Fact]
    public async Task AjouterStatutEleveAsync_refuse_un_libelle_vide()
    {
        var (vm, _, _, _, _, _, _, _, statuts, _) = CreerViewModel();
        await AttendreAsync(() => true);

        await vm.AjouterStatutEleveCommand.ExecuteAsync(null);

        Assert.Equal("Le libellé est obligatoire (ex. « Transféré »).", vm.NouveauStatutLibelleErreur);
        Assert.Empty(statuts.Statuts);
    }

    [Fact]
    public async Task AjouterStatutEleveAsync_refuse_un_doublon_de_code()
    {
        var (vm, _, _, _, _, _, _, _, statuts, _) = CreerViewModel();
        await AttendreAsync(() => true);
        vm.NouveauStatutLibelle = "Abandon";
        await vm.AjouterStatutEleveCommand.ExecuteAsync(null);

        vm.NouveauStatutLibelle = "abandon"; // même code dérivé (ABANDON), casse différente
        await vm.AjouterStatutEleveCommand.ExecuteAsync(null);

        Assert.Equal("Un statut équivalent existe déjà.", vm.NouveauStatutLibelleErreur);
        Assert.Single(statuts.Statuts);
    }

    [Fact]
    public async Task AjouterStatutEnseignantAsync_derive_le_code_du_libelle()
    {
        var (vm, _, _, _, _, _, _, _, _, statutsEns) = CreerViewModel();
        await AttendreAsync(() => true);

        vm.NouveauStatutEnseignantLibelle = "Vacataire";
        await vm.AjouterStatutEnseignantCommand.ExecuteAsync(null);

        var statut = Assert.Single(statutsEns.Statuts);
        Assert.Equal("VACATAIRE", statut.Code);
        Assert.Equal("Vacataire", statut.Libelle);
        Assert.Single(vm.StatutsEnseignants);
    }

    [Fact]
    public async Task AjouterStatutEnseignantAsync_refuse_un_libelle_vide()
    {
        var (vm, _, _, _, _, _, _, _, _, statutsEns) = CreerViewModel();
        await AttendreAsync(() => true);

        await vm.AjouterStatutEnseignantCommand.ExecuteAsync(null);

        Assert.Equal("Le libellé est obligatoire (ex. « Vacataire »).", vm.NouveauStatutEnseignantLibelleErreur);
        Assert.Empty(statutsEns.Statuts);
    }

    [Fact]
    public async Task AjouterStatutEnseignantAsync_refuse_un_doublon_de_code()
    {
        var (vm, _, _, _, _, _, _, _, _, statutsEns) = CreerViewModel();
        await AttendreAsync(() => true);
        vm.NouveauStatutEnseignantLibelle = "Permanent";
        await vm.AjouterStatutEnseignantCommand.ExecuteAsync(null);

        vm.NouveauStatutEnseignantLibelle = "permanent"; // même code dérivé (PERMANENT), casse différente
        await vm.AjouterStatutEnseignantCommand.ExecuteAsync(null);

        Assert.Equal("Un statut équivalent existe déjà.", vm.NouveauStatutEnseignantLibelleErreur);
        Assert.Single(statutsEns.Statuts);
    }
}
