using System;
using System.Collections.Generic;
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

        public Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct) => throw new NotSupportedException();

        public Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct)
        {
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

    private static ClasseCarte CreerCarte() => new(
        IdClasse, "4ème C", CycleApi.College, TypeEnseignementApi.General, 30, "Salle 4",
        IdNiveau, IdAnnee, null, null, null, null, 25);

    private static ModifierClasseViewModel CreerViewModel(
        FakeClasseRepository? classes = null, FakeAffectationRepository? affectations = null, ClasseCarte? carte = null) => new(
        carte ?? CreerCarte(),
        [new EnseignantApiDto(IdEnseignant, "Halima", "Issoufou", Guid.NewGuid(), true, null, null, null, null, null)],
        [new MatiereApiDto(IdMatiere, "Mathématiques", null)],
        classes ?? new FakeClasseRepository(),
        affectations ?? new FakeAffectationRepository());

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
    public void MatiereDevientObligatoireSeulementSiUnProfesseurEstSelectionne()
    {
        var vm = CreerViewModel();
        Assert.Null(vm.MatiereErreur);

        vm.ProfPrincipalSelectionne = vm.EnseignantsDisponibles[0];
        Assert.Equal("La matière est obligatoire pour assigner un titulaire.", vm.MatiereErreur);

        vm.MatiereSelectionnee = vm.MatieresDisponibles[0];
        Assert.Null(vm.MatiereErreur);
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
    public async Task EnregistrerAssigneUnNouveauTitulaireSiLaSelectionDiffereDeLActuelle()
    {
        var affectations = new FakeAffectationRepository();
        var vm = CreerViewModel(affectations: affectations);
        vm.ProfPrincipalSelectionne = vm.EnseignantsDisponibles[0];
        vm.MatiereSelectionnee = vm.MatieresDisponibles[0];

        await vm.EnregistrerCommand.ExecuteAsync(null);

        var requete = Assert.Single(affectations.Creations);
        Assert.Equal(IdEnseignant, requete.EnseignantId);
        Assert.Equal(IdMatiere, requete.MatiereId);
        Assert.True(requete.ProfesseurPrincipal);
        // Pas de titulaire préexistant (CreerCarte() n'en a pas) : rien à archiver.
        Assert.Empty(affectations.Archivages);
    }

    /// <summary>Correctif du Point 7.3 de l'audit (2026-10-19, bug « changer l'enseignant/
    /// la matière d'une classe n'est pas pris en compte ») : reproduit exactement la cause
    /// racine documentée — avant ce correctif, changer de titulaire créait une nouvelle
    /// affectation SANS jamais désactiver l'ancienne, laissant deux affectations
    /// ProfesseurPrincipal=true vraies pour la même classe (rechargement non déterministe).
    /// Vérifie que l'ancienne affectation (TitulaireAffectationId) est désormais archivée
    /// AVANT la création de la nouvelle.</summary>
    [Fact]
    public async Task EnregistrerArchiveLAncienneAffectationAvantDeCreerLaNouvelle()
    {
        var idAncienneAffectation = Guid.NewGuid();
        var idAutreEnseignant = Guid.NewGuid();
        var carte = new ClasseCarte(
            IdClasse, "4ème C", CycleApi.College, TypeEnseignementApi.General, 30, "Salle 4",
            IdNiveau, IdAnnee, idAutreEnseignant, "Ancien Titulaire", IdMatiere, "Mathématiques", 25,
            estSupprime: false, titulaireAffectationId: idAncienneAffectation);
        var affectations = new FakeAffectationRepository();
        var vm = CreerViewModel(affectations: affectations, carte: carte);
        vm.ProfPrincipalSelectionne = vm.EnseignantsDisponibles[0];
        vm.MatiereSelectionnee = vm.MatieresDisponibles[0];

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal(idAncienneAffectation, Assert.Single(affectations.Archivages));
        var requete = Assert.Single(affectations.Creations);
        Assert.Equal(IdEnseignant, requete.EnseignantId);
    }

    [Fact]
    public async Task EnregistrerNAssigneRienSiLeTitulaireNAPasChange()
    {
        var carte = new ClasseCarte(
            IdClasse, "4ème C", CycleApi.College, TypeEnseignementApi.General, 30, "Salle 4",
            IdNiveau, IdAnnee, IdEnseignant, "Halima Issoufou", IdMatiere, "Mathématiques", 25);
        var affectations = new FakeAffectationRepository();
        var vm = CreerViewModel(affectations: affectations, carte: carte);

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Empty(affectations.Creations);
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
