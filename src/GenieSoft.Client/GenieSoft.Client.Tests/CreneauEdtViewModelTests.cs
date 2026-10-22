using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.EmploiDuTemps;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre la revue d'équipe du 2026-10-05 (RAPPORT.md, module Emploi du
/// temps) : les 7 jours (Dimanche manquait), les horaires élargis/resserrés,
/// DomainException catchée dans EnregistrerAsync (même défaut que celui
/// corrigé le 2026-10-01 dans MatieresFicheViewModel.AjouterCoefficientAsync
/// et le 2026-10-05 dans ModifierMatiereViewModel.EnregistrerAsync), et la
/// nouvelle capacité "Archiver un créneau" (confirmation inline, voir le
/// commentaire de tête de CreneauEdtViewModel pour le pourquoi).
/// </summary>
public class CreneauEdtViewModelTests
{
    private sealed class FakeCreneauEdtRepository : ICreneauEdtRepository
    {
        public CreerCreneauApiRequest? DerniereCreation;
        public bool DoitRefuserModifierCommeIntrouvable { get; set; }
        public bool DoitRefuserArchiverCommeIntrouvable { get; set; }
        public bool ArchiverAppele { get; private set; }

        public Task<IReadOnlyList<CreneauEdtApiDto>> ObtenirCreneauxAsync(Guid? classeId, Guid? enseignantId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<CreneauEdtApiDto>>([]);

        public Task<Guid> CreerCreneauAsync(CreerCreneauApiRequest requete, CancellationToken ct)
        {
            DerniereCreation = requete;
            return Task.FromResult(Guid.NewGuid());
        }

        public Task ModifierCreneauAsync(Guid creneauId, ModifierCreneauApiRequest requete, CancellationToken ct)
        {
            if (DoitRefuserModifierCommeIntrouvable)
                throw new DomainException("Créneau introuvable.");
            return Task.CompletedTask;
        }

        public Task ArchiverCreneauAsync(Guid creneauId, CancellationToken ct)
        {
            if (DoitRefuserArchiverCommeIntrouvable)
                throw new DomainException("Créneau introuvable.");
            ArchiverAppele = true;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeMatiereRepository(Guid matiereId) : IMatiereRepository
    {
        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<MatiereApiDto>>([new MatiereApiDto(matiereId, "Mathématiques", "MATH")]);
        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
        public Task ReactiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeEnseignantRepository(Guid enseignantId) : IEnseignantRepository
    {
        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<EnseignantApiDto>>([new EnseignantApiDto(enseignantId, "Fatouma", "Oumarou", Guid.NewGuid(), true, null, null, null, null, null)]);
        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeClasseRepository(Guid classeId) : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<ClasseApiDto>>([new ClasseApiDto(classeId, "6ème A", Guid.NewGuid(), null, Guid.NewGuid(), null, CycleApi.College, TypeEnseignementApi.General, null)]);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeAnneeScolaireRepository(Guid anneeId) : IAnneeScolaireRepository
    {
        public FakeAnneeScolaireRepository() : this(Guid.NewGuid()) { }

        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>([new AnneeScolaireApiDto(anneeId, "2026-2027", DateTime.UtcNow, DateTime.UtcNow.AddMonths(9))]);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
    }

    /// <summary>En modification, les Fake*Repository doivent résoudre les
    /// MÊMES identifiants que <paramref name="creneauAModifier"/> — sinon
    /// ChargerAsync ne retrouve aucune correspondance dans *Disponibles,
    /// ClasseSelectionnee/MatiereSelectionnee/EnseignantSelectionne restent
    /// null, et EnregistrerAsync refuse dès son premier garde-fou.</summary>
    private static (Guid classeId, Guid matiereId, Guid enseignantId) CreerCreneauViewModel(
        out CreneauEdtViewModel vm, out FakeCreneauEdtRepository creneaux, bool creation = true, CreneauEdtApiDto? creneauAModifier = null,
        IReadOnlyList<CreneauEdtApiDto>? existants = null, Guid? anneeId = null, Guid? classeImposee = null, Guid? enseignantImpose = null)
    {
        var classeId = creneauAModifier?.ClasseId ?? classeImposee ?? Guid.NewGuid();
        var matiereId = creneauAModifier?.MatiereId ?? Guid.NewGuid();
        var enseignantId = creneauAModifier?.EnseignantId ?? enseignantImpose ?? Guid.NewGuid();
        creneaux = new FakeCreneauEdtRepository();
        var matieres = new FakeMatiereRepository(matiereId);
        var enseignants = new FakeEnseignantRepository(enseignantId);
        var classes = new FakeClasseRepository(classeId);
        var annees = anneeId is { } id ? new FakeAnneeScolaireRepository(id) : new FakeAnneeScolaireRepository();

        vm = creation
            ? new CreneauEdtViewModel(existants ?? [], new SujetEdtOption(classeId, "6ème A"), null, creneaux, matieres, enseignants, classes, annees)
            : new CreneauEdtViewModel(existants ?? [creneauAModifier!], creneauAModifier!, "6ème A", creneaux, matieres, enseignants, classes, annees);

        return (classeId, matiereId, enseignantId);
    }

    private static async Task AttendreChargementAsync(CreneauEdtViewModel vm)
    {
        for (var i = 0; i < 100 && vm.EstChargement; i++) await Task.Delay(10);
    }

    [Fact]
    public void JoursDisponibles_contient_les_7_jours_dimanche_inclus()
    {
        CreerCreneauViewModel(out var vm, out _);

        Assert.Equal(7, vm.JoursDisponibles.Count);
        Assert.Equal("Dimanche", vm.JoursDisponibles[6]);
    }

    [Fact]
    public void Horaires_couvre_5h_a_23h_par_pas_de_15_minutes()
    {
        CreerCreneauViewModel(out var vm, out _);

        Assert.Contains(vm.Horaires, h => h.Valeur == TimeSpan.FromHours(5));
        Assert.Contains(vm.Horaires, h => h.Valeur == TimeSpan.FromHours(23));
        Assert.Contains(vm.Horaires, h => h.Valeur == new TimeSpan(8, 15, 0));
    }

    [Fact]
    public async Task EnregistrerUnCreneauLeDimancheEnvoieLeJour7()
    {
        var (classeId, matiereId, enseignantId) = CreerCreneauViewModel(out var vm, out var creneaux);
        await AttendreChargementAsync(vm);

        vm.ClasseSelectionnee = new SujetEdtOption(classeId, "6ème A");
        vm.MatiereSelectionnee = new SujetEdtOption(matiereId, "Mathématiques");
        vm.EnseignantSelectionne = new SujetEdtOption(enseignantId, "Fatouma Oumarou");
        vm.JourIndex = 6;
        vm.HeureDebutSelectionnee = vm.Horaires[0];
        vm.HeureFinSelectionnee = vm.Horaires[1];

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal(7, creneaux.DerniereCreation?.JourSemaine);
    }

    private static CreneauEdtApiDto CoursExistant(
        Guid classe, Guid enseignant, Guid annee, string? salle = null, int jour = 1, double debut = 8, double fin = 9) =>
        new(Guid.NewGuid(), classe, Guid.NewGuid(), enseignant, annee, jour, TimeSpan.FromHours(debut), TimeSpan.FromHours(fin), salle);

    private static void Remplir(CreneauEdtViewModel vm, Guid classeId, Guid matiereId, Guid enseignantId)
    {
        vm.ClasseSelectionnee = new SujetEdtOption(classeId, "6ème A");
        vm.MatiereSelectionnee = new SujetEdtOption(matiereId, "Mathématiques");
        vm.EnseignantSelectionne = new SujetEdtOption(enseignantId, "Fatouma Oumarou");
    }

    /// <summary>Point 8.1 de l'audit : le conflit n'était qu'un avertissement, l'enregistrement
    /// passait quand même, et la classe n'était jamais comparée. Désormais le message est précis
    /// et l'enregistrement est refusé tant que la classe, l'enseignant ou la salle sont pris.</summary>
    [Fact]
    public async Task UneClasseDejaPriseBloqueLEnregistrementAvecUnMessagePrecis()
    {
        var annee = Guid.NewGuid();
        var classe = Guid.NewGuid();
        var (_, matiereId, enseignantId) = CreerCreneauViewModel(out var vm, out var creneaux,
            existants: [CoursExistant(classe, Guid.NewGuid(), annee, jour: 1, debut: 8, fin: 9)], anneeId: annee, classeImposee: classe);
        await AttendreChargementAsync(vm);
        Remplir(vm, classe, matiereId, enseignantId);

        Assert.Equal("Cette classe a déjà un cours lundi de 8h00 à 9h00.", vm.MessageConflit);
        Assert.False(vm.PeutEnregistrer);

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Null(creneaux.DerniereCreation);
        Assert.NotNull(vm.MessageErreur);
    }

    [Fact]
    public async Task UneSalleDejaOccupeeBloqueEtLibererLaSalleDebloque()
    {
        var annee = Guid.NewGuid();
        var (classeId, matiereId, enseignantId) = CreerCreneauViewModel(out var vm, out var creneaux,
            existants: [CoursExistant(Guid.NewGuid(), Guid.NewGuid(), annee, salle: "B12", jour: 1, debut: 8, fin: 9)], anneeId: annee);
        await AttendreChargementAsync(vm);
        Remplir(vm, classeId, matiereId, enseignantId);

        vm.Salle = "b12";
        Assert.Equal("La salle « b12 » est déjà occupée lundi de 8h00 à 9h00.", vm.MessageConflit);
        Assert.False(vm.PeutEnregistrer);

        vm.Salle = "C3";
        Assert.Null(vm.MessageConflit);
        Assert.True(vm.PeutEnregistrer);

        await vm.EnregistrerCommand.ExecuteAsync(null);
        Assert.Equal("C3", creneaux.DerniereCreation?.Salle);
    }

    [Fact]
    public async Task UnCoursDUneAutreAnneeOuUnCoursQuiSeTermineAvantNeBloquePas()
    {
        var annee = Guid.NewGuid();
        var classe = Guid.NewGuid();
        var enseignant = Guid.NewGuid();
        var (_, matiereId, _) = CreerCreneauViewModel(out var vm, out var creneaux,
            existants:
            [
                CoursExistant(classe, enseignant, Guid.NewGuid(), jour: 1, debut: 8, fin: 9),   // autre année
                CoursExistant(classe, enseignant, annee, jour: 1, debut: 7, fin: 8),            // finit quand le nôtre commence
            ],
            anneeId: annee, classeImposee: classe, enseignantImpose: enseignant);
        await AttendreChargementAsync(vm);
        Remplir(vm, classe, matiereId, enseignant);

        Assert.Null(vm.MessageConflit);
        Assert.True(vm.PeutEnregistrer);

        await vm.EnregistrerCommand.ExecuteAsync(null);
        Assert.NotNull(creneaux.DerniereCreation);
    }

    [Fact]
    public async Task ModifierUnCreneauNeLeMetPasEnConflitAvecLuiMeme()
    {
        var creneau = CoursExistant(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), salle: "B12");
        CreerCreneauViewModel(out var vm, out _, creation: false, creneauAModifier: creneau);
        await AttendreChargementAsync(vm);

        Assert.Null(vm.MessageConflit);
        Assert.True(vm.PeutEnregistrer);
    }

    [Fact]
    public void PeutArchiver_est_faux_en_creation_et_vrai_en_modification()
    {
        CreerCreneauViewModel(out var creation, out _);
        Assert.False(creation.PeutArchiver);

        var creneauExistant = new CreneauEdtApiDto(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null);
        CreerCreneauViewModel(out var modification, out _, creation: false, creneauAModifier: creneauExistant);
        Assert.True(modification.PeutArchiver);
    }

    /// <summary>Même défaut, même cause que le plantage corrigé le
    /// 2026-10-01 dans MatieresFicheViewModel.AjouterCoefficientAsync :
    /// ServiceCreneauxEdtLocal (SQLite, hors-ligne-first) lève
    /// DomainException("Créneau introuvable.") si le créneau a été archivé
    /// entre l'ouverture de cette modale et "Enregistrer". Sans le catch,
    /// l'exception s'échappait du [RelayCommand] async.</summary>
    [Fact]
    public async Task EnregistrerSurUnCreneauArchiveEntreTempsAfficheUnMessageClairSansPlanter()
    {
        var creneauExistant = new CreneauEdtApiDto(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null);
        var (_, _, _) = CreerCreneauViewModel(out var vm, out var creneaux, creation: false, creneauAModifier: creneauExistant);
        creneaux.DoitRefuserModifierCommeIntrouvable = true;
        await AttendreChargementAsync(vm);

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal("Créneau introuvable.", vm.MessageErreur);
        Assert.False(vm.EstEnCours);
    }

    [Fact]
    public void DemanderArchivage_affiche_la_confirmation_inline()
    {
        var creneauExistant = new CreneauEdtApiDto(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null);
        CreerCreneauViewModel(out var vm, out _, creation: false, creneauAModifier: creneauExistant);

        vm.DemanderArchivageCommand.Execute(null);
        Assert.True(vm.DemandeConfirmationArchivage);

        vm.AnnulerArchivageCommand.Execute(null);
        Assert.False(vm.DemandeConfirmationArchivage);
    }

    [Fact]
    public async Task ConfirmerArchivageAppelleLeRepositoryEtFermeLaModaleEnSucces()
    {
        var creneauExistant = new CreneauEdtApiDto(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null);
        CreerCreneauViewModel(out var vm, out var creneaux, creation: false, creneauAModifier: creneauExistant);
        bool? resultat = null;
        vm.Rattacher(r => resultat = r);

        await vm.ConfirmerArchivageCommand.ExecuteAsync(null);

        Assert.True(creneaux.ArchiverAppele);
        Assert.True(vm.ArchiveReussi);
        Assert.Equal(true, resultat);
        Assert.False(vm.DemandeConfirmationArchivage);
    }

    /// <summary>Même défaut de classe que EnregistrerAsync — un deuxième
    /// poste a pu archiver ce créneau entre-temps.</summary>
    [Fact]
    public async Task ConfirmerArchivageSurUnCreneauDejaArchiveAfficheUnMessageClairSansPlanter()
    {
        var creneauExistant = new CreneauEdtApiDto(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null);
        CreerCreneauViewModel(out var vm, out var creneaux, creation: false, creneauAModifier: creneauExistant);
        creneaux.DoitRefuserArchiverCommeIntrouvable = true;

        await vm.ConfirmerArchivageCommand.ExecuteAsync(null);

        Assert.Equal("Créneau introuvable.", vm.MessageErreur);
        Assert.False(vm.EstEnCours);
    }
}
