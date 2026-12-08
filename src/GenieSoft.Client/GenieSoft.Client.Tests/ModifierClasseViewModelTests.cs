using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Classes;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre ModifierClasseViewModel après la revue "équipe pluridisciplinaire"
/// du 2026-10-04 (RAPPORT.md §45, même rigueur que §44 sur
/// ClassesNouveauViewModel) : validation vivante, bornes alignées sur
/// ModifierClasseValidator, "Effectif maximum" arrondi et borné à [1, 500],
/// formulaire verrouillé pendant l'envoi, message d'échec contextualisé.
/// Aucun test n'existait pour ce ViewModel avant cette revue.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ModifierClasseViewModelTests
{
    private sealed class FakeClasseRepository : IClasseRepository
    {
        public List<(Guid ClasseId, ModifierClasseApiRequest Requete)> Modifications { get; } = [];
        public Exception? ExceptionAModifier { get; set; }

        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();

        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct)
        {
            if (ExceptionAModifier is not null) throw ExceptionAModifier;
            Modifications.Add((classeId, requete));
            return Task.CompletedTask;
        }

        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeAffectationRepository : IAffectationEnseignantRepository
    {
        public List<CreerAffectationEnseignantApiRequest> Creations { get; } = [];
        public List<Guid> Archivages { get; } = [];
        public Guid? MatiereEnEchec { get; set; }

        public Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct) => throw new NotSupportedException();

        public Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct)
        {
            if (requete.MatiereId == MatiereEnEchec) throw new AppelApiEchoueException("Matière indisponible.");
            Creations.Add(requete);
            return Task.FromResult(Guid.NewGuid());
        }

        public Task ArchiverAffectationEnseignantAsync(Guid affectationEnseignantId, CancellationToken ct)
        {
            Archivages.Add(affectationEnseignantId);
            return Task.CompletedTask;
        }
    }

    private static readonly Guid IdClasse = Guid.NewGuid();
    private static readonly Guid IdNiveau = Guid.NewGuid();
    private static readonly Guid IdAnnee = Guid.NewGuid();
    private static readonly Guid IdEnseignant = Guid.NewGuid();
    private static readonly Guid IdMatiere = Guid.NewGuid();
    private static readonly Guid IdMatiereFrancais = Guid.NewGuid();
    private static readonly Guid IdAutreEnseignant = Guid.NewGuid();

    private static ClasseCarte CreerCarte() => new(
        IdClasse, "4ème C", CycleApi.College, TypeEnseignementApi.General, 30, "Salle 4",
        IdNiveau, IdAnnee, null, null, null, null, 25);

    private static AffectationEnseignantApiDto Existante(Guid matiereId, Guid enseignantId, bool titulaire = false) =>
        new(Guid.NewGuid(), enseignantId, IdClasse, matiereId, IdAnnee, null, null, titulaire);

    private static ModifierClasseViewModel CreerViewModel(
        FakeClasseRepository? classes = null, FakeAffectationRepository? affectations = null, ClasseCarte? carte = null,
        IReadOnlyList<AffectationEnseignantApiDto>? existantes = null) => new(
        carte ?? CreerCarte(),
        [
            new EnseignantApiDto(IdEnseignant, "Halima", "Issoufou", Guid.NewGuid(), true, null, null, null, null, null, MatiereIds: [IdMatiere, IdMatiereFrancais]),
            new EnseignantApiDto(IdAutreEnseignant, "Moussa", "Abdou", Guid.NewGuid(), true, null, null, null, null, null, MatiereIds: [IdMatiere, IdMatiereFrancais]),
        ],
        [new MatiereApiDto(IdMatiere, "Mathématiques", null), new MatiereApiDto(IdMatiereFrancais, "Français", null)],
        existantes ?? [],
        classes ?? new FakeClasseRepository(),
        affectations ?? new FakeAffectationRepository());

    private static LigneMatiereEnseignee Ligne(ModifierClasseViewModel vm, Guid matiereId) =>
        vm.Matieres.Lignes.Single(l => l.Matiere.Id == matiereId);

    [Fact]
    public void LaValidationEstVivanteDesLaFrappe()
    {
        var vm = CreerViewModel();

        vm.Nom = "";
        Assert.Equal("Le nom de la classe est obligatoire.", vm.NomErreur);

        vm.Nom = "4ème D";
        Assert.Null(vm.NomErreur);
    }

    [Fact]
    public void NomRefuseAuDelaDe100Caracteres()
    {
        var vm = CreerViewModel();
        vm.Nom = new string('A', 101);
        Assert.Equal("Le nom de la classe ne doit pas dépasser 100 caractères.", vm.NomErreur);
    }

    [Fact]
    public void SalleHabituelleRefuseAuDelaDe100Caracteres()
    {
        var vm = CreerViewModel();
        vm.SalleHabituelle = new string('A', 101);
        Assert.Equal("La salle habituelle ne doit pas dépasser 100 caractères.", vm.SalleHabituelleErreur);
    }

    [Fact]
    public void EffectifMaximumEstArrondiALEntierDesLaSaisie()
    {
        var vm = CreerViewModel();
        vm.EffectifMaximum = 29.6m;
        Assert.Equal(30m, vm.EffectifMaximum);
    }

    [Fact]
    public void EffectifMaximumRefuseAuDelaDe500()
    {
        var vm = CreerViewModel();
        vm.EffectifMaximum = 501;
        Assert.Equal("L'effectif maximum doit être compris entre 1 et 500.", vm.EffectifMaximumErreur);
    }

    [Fact]
    public void LesMatieresEnseigneesPartentDesAffectationsExistantes()
    {
        var vm = CreerViewModel(existantes: [Existante(IdMatiere, IdEnseignant, titulaire: true), Existante(IdMatiereFrancais, IdAutreEnseignant)]);

        Assert.True(Ligne(vm, IdMatiere).EstCochee);
        Assert.Equal(IdEnseignant, Ligne(vm, IdMatiere).Enseignant!.Id);
        Assert.True(Ligne(vm, IdMatiereFrancais).EstCochee);
        Assert.Same(Ligne(vm, IdMatiere), vm.Matieres.Titulaire);
    }

    [Fact]
    public async Task UneMatiereCocheeSansEnseignantBloqueLEnregistrement()
    {
        var classes = new FakeClasseRepository();
        var vm = CreerViewModel(classes);
        Ligne(vm, IdMatiere).EstCochee = true;

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Empty(classes.Modifications);
        Assert.Equal("Choisissez l'enseignant de cette matière.", Ligne(vm, IdMatiere).Erreur);
    }

    [Fact]
    public async Task EnregistrerEnvoieLaModificationEtFermeLaModaleEnSucces()
    {
        var classes = new FakeClasseRepository();
        var vm = CreerViewModel(classes);
        bool? resultat = null;
        vm.Rattacher(r => resultat = r);
        vm.Nom = "4ème D";
        vm.EffectifMaximum = 32;
        vm.SalleHabituelle = "Salle 9";

        await vm.EnregistrerCommand.ExecuteAsync(null);

        var (classeId, requete) = Assert.Single(classes.Modifications);
        Assert.Equal(IdClasse, classeId);
        Assert.Equal("4ème D", requete.Nom);
        Assert.Equal(32, requete.Capacite);
        Assert.Equal("Salle 9", requete.Salle);
        Assert.True(resultat);
    }

    [Fact]
    public async Task EnregistrerNEnvoieRienSiLeNomEstVide()
    {
        var classes = new FakeClasseRepository();
        var vm = CreerViewModel(classes);
        vm.Nom = "";

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Empty(classes.Modifications);
        Assert.Equal("Le nom de la classe est obligatoire.", vm.NomErreur);
    }

    [Fact]
    public async Task EnregistrerCreeLAffectationDesMatieresCocheesEtDuTitulaire()
    {
        var affectations = new FakeAffectationRepository();
        var vm = CreerViewModel(affectations: affectations);
        Ligne(vm, IdMatiere).EstCochee = true;
        Ligne(vm, IdMatiere).Enseignant = Ligne(vm, IdMatiere).Enseignants.Single(e => e.Id == IdEnseignant);
        Ligne(vm, IdMatiereFrancais).EstCochee = true;
        Ligne(vm, IdMatiereFrancais).Enseignant = Ligne(vm, IdMatiereFrancais).Enseignants.Single(e => e.Id == IdAutreEnseignant);
        vm.Matieres.Titulaire = Ligne(vm, IdMatiere);

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal(2, affectations.Creations.Count);
        var titulaire = affectations.Creations.Single(a => a.MatiereId == IdMatiere);
        Assert.Equal(IdEnseignant, titulaire.EnseignantId);
        Assert.True(titulaire.ProfesseurPrincipal);
        Assert.Equal(IdClasse, titulaire.ClasseId);
        Assert.Equal(IdAnnee, titulaire.AnneeScolaireId);
        Assert.False(affectations.Creations.Single(a => a.MatiereId == IdMatiereFrancais).ProfesseurPrincipal);
        Assert.Empty(affectations.Archivages);
    }

    /// <summary>Correctif du Point 7.3 de l'audit (2026-10-19, bug « changer l'enseignant/
    /// la matière d'une classe n'est pas pris en compte ») : avant ce correctif, changer de
    /// titulaire créait une nouvelle affectation SANS jamais désactiver l'ancienne, laissant deux
    /// affectations ProfesseurPrincipal=true vraies pour la même classe (rechargement non
    /// déterministe). L'ancienne affectation est archivée et la nouvelle prend sa place.</summary>
    [Fact]
    public async Task ChangerLEnseignantArchiveLAncienneAffectationEtCreeLaNouvelle()
    {
        var ancienne = Existante(IdMatiere, IdAutreEnseignant, titulaire: true);
        var affectations = new FakeAffectationRepository();
        var vm = CreerViewModel(affectations: affectations, existantes: [ancienne]);
        Ligne(vm, IdMatiere).Enseignant = Ligne(vm, IdMatiere).Enseignants.Single(e => e.Id == IdEnseignant);

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal(ancienne.Id, Assert.Single(affectations.Archivages));
        var requete = Assert.Single(affectations.Creations);
        Assert.Equal(IdEnseignant, requete.EnseignantId);
        Assert.True(requete.ProfesseurPrincipal);
    }

    [Fact]
    public async Task EnregistrerNeToucheAucuneAffectationSiRienNAChange()
    {
        var affectations = new FakeAffectationRepository();
        var vm = CreerViewModel(affectations: affectations, existantes: [Existante(IdMatiere, IdEnseignant, titulaire: true)]);

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Empty(affectations.Creations);
        Assert.Empty(affectations.Archivages);
    }

    [Fact]
    public async Task UneMatiereEnEchecLaisseLaModaleOuverteEtUnNouvelEssaiNeDupliqueRien()
    {
        var classes = new FakeClasseRepository();
        var affectations = new FakeAffectationRepository { MatiereEnEchec = IdMatiereFrancais };
        var vm = CreerViewModel(classes, affectations);
        bool? resultat = null;
        vm.Rattacher(r => resultat = r);
        Ligne(vm, IdMatiere).EstCochee = true;
        Ligne(vm, IdMatiere).Enseignant = Ligne(vm, IdMatiere).Enseignants.Single(e => e.Id == IdEnseignant);
        Ligne(vm, IdMatiereFrancais).EstCochee = true;
        Ligne(vm, IdMatiereFrancais).Enseignant = Ligne(vm, IdMatiereFrancais).Enseignants.Single(e => e.Id == IdEnseignant);

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Null(resultat);
        Assert.Equal(
            "4ème C a été modifiée, mais certaines matières n'ont pas pu être enregistrées : Français : Matière indisponible.",
            vm.MessageErreur);
        Assert.Equal(IdMatiere, Assert.Single(affectations.Creations).MatiereId);

        affectations.MatiereEnEchec = null;
        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.True(resultat);
        Assert.Equal(2, affectations.Creations.Count);
        Assert.Single(affectations.Creations, a => a.MatiereId == IdMatiere);
    }

    [Fact]
    public async Task AnnulerApresUnEnregistrementPartielSignaleQueLaClasseAChange()
    {
        var affectations = new FakeAffectationRepository { MatiereEnEchec = IdMatiereFrancais };
        var vm = CreerViewModel(affectations: affectations);
        bool? resultat = null;
        vm.Rattacher(r => resultat = r);
        Ligne(vm, IdMatiereFrancais).EstCochee = true;
        Ligne(vm, IdMatiereFrancais).Enseignant = Ligne(vm, IdMatiereFrancais).Enseignants[0];

        await vm.EnregistrerCommand.ExecuteAsync(null);
        vm.AnnulerCommand.Execute(null);

        // La classe a déjà été modifiée : l'appelant doit recharger ses données.
        Assert.True(resultat);
    }

    [Fact]
    public async Task EchecDeLaModificationEstContextualise()
    {
        var classes = new FakeClasseRepository { ExceptionAModifier = new AppelApiEchoueException("Erreur serveur.") };
        var vm = CreerViewModel(classes);

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal("Impossible de modifier 4ème C : Erreur serveur.", vm.MessageErreur);
    }

    [Fact]
    public void AnnulerFermeLaModaleSansEnregistrer()
    {
        var vm = CreerViewModel();
        bool? resultat = null;
        vm.Rattacher(r => resultat = r);

        vm.AnnulerCommand.Execute(null);

        Assert.False(resultat);
    }
}
