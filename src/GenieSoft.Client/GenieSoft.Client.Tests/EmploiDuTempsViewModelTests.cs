using Avalonia.Headless;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.EmploiDuTemps;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Coverage ajoutée le 2026-09-28 en préalable à la migration DI du pilote
/// (docs/superpowers/specs/2026-09-28-conteneur-injection-dependances-design.md) :
/// aucun test n'existait sur ce ViewModel avant ce chantier.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class EmploiDuTempsViewModelTests
{
    private sealed class FakeCreneauEdtRepository(IReadOnlyList<CreneauEdtApiDto> creneaux) : ICreneauEdtRepository
    {
        public FakeCreneauEdtRepository() : this([]) { }
        public bool ObtenirCreneauxAppele { get; private set; }

        public Task<IReadOnlyList<CreneauEdtApiDto>> ObtenirCreneauxAsync(Guid? classeId, Guid? enseignantId, CancellationToken ct)
        {
            ObtenirCreneauxAppele = true;
            return Task.FromResult(creneaux);
        }

        public List<CreerCreneauApiRequest> Crees { get; } = [];
        public Task<Guid> CreerCreneauAsync(CreerCreneauApiRequest requete, CancellationToken ct) { Crees.Add(requete); return Task.FromResult(Guid.NewGuid()); }
        public Task ModifierCreneauAsync(Guid creneauId, ModifierCreneauApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverCreneauAsync(Guid creneauId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakePeriodes(List<PeriodeEdtApiDto> periodes) : IServicePeriodesEdt
    {
        public List<Guid> Dupliquees { get; } = [];
        public Task<IReadOnlyList<PeriodeEdtApiDto>> ObtenirPeriodesAsync(Guid classeId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<PeriodeEdtApiDto>>(periodes.Where(p => p.ClasseId == classeId).OrderBy(p => p.DateDebut).ToList());
        public Task<PeriodeEdtApiDto?> TrouverPeriodeAsync(Guid classeId, DateTime jour, CancellationToken ct) => throw new NotSupportedException();
        public Task<Guid> CreerPeriodeAsync(Guid classeId, Guid anneeScolaireId, DateTime dateDebut, DateTime dateFin, string? libelle, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierPeriodeAsync(Guid periodeId, DateTime dateDebut, DateTime dateFin, string? libelle, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverPeriodeAsync(Guid periodeId, CancellationToken ct) => throw new NotSupportedException();
        public Task<Guid> DupliquerVersPeriodeSuivanteAsync(Guid periodeId, CancellationToken ct)
        {
            Dupliquees.Add(periodeId);
            var source = periodes.Single(p => p.Id == periodeId);
            var copie = source with { Id = Guid.NewGuid(), DateDebut = source.DateDebut.AddDays(7), DateFin = source.DateFin.AddDays(7) };
            periodes.Add(copie);
            return Task.FromResult(copie.Id);
        }
    }

    private sealed class FakeMatiereRepository(IReadOnlyList<MatiereApiDto> matieres) : IMatiereRepository
    {
        public FakeMatiereRepository() : this([]) { }
        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct) => Task.FromResult(matieres);
        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
        public Task ReactiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeEnseignantRepository(IReadOnlyList<EnseignantApiDto> enseignants) : IEnseignantRepository
    {
        public FakeEnseignantRepository() : this([]) { }
        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct) => Task.FromResult(enseignants);
        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeClasseRepository(IReadOnlyList<ClasseApiDto> classes) : IClasseRepository
    {
        public FakeClasseRepository() : this([]) { }
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => Task.FromResult(classes);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeAnneeScolaireRepository(IReadOnlyList<AnneeScolaireApiDto>? annees = null) : IAnneeScolaireRepository
    {
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct) => Task.FromResult(annees ?? []);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
    }

    [Fact]
    public async Task Constructeur_DI_testable_charge_les_creneaux_via_le_repository_injecte()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test Utilisateur", []);
        try
        {
            var creneaux = new FakeCreneauEdtRepository();
            var vm = new EmploiDuTempsViewModel(creneaux, new FakeMatiereRepository(), new FakeEnseignantRepository(), new FakeClasseRepository(), new FakeAnneeScolaireRepository());

            for (var i = 0; i < 100 && !creneaux.ObtenirCreneauxAppele; i++) await Task.Delay(10);

            Assert.True(creneaux.ObtenirCreneauxAppele);
            Assert.Null(vm.ErreurChargement);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task LaGrilleCommenceA8hEtNonA7hQuandTousLesCreneauxYTiennent()
    {
        // Reproduit le bug réel (2026-09-30) : un créneau créé à 8h-9h faisait
        // quand même apparaître une heure creuse à 7h en haut de la grille,
        // un plancher figé en dur jamais resserré à la plage réellement utilisée.
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test Utilisateur", []);
        try
        {
            var classeId = Guid.NewGuid();
            var classes = new List<ClasseApiDto>
            {
                new(classeId, "6ème A", Guid.NewGuid(), null, Guid.NewGuid(), null, CycleApi.College, TypeEnseignementApi.General, null),
            };
            var creneaux = new List<CreneauEdtApiDto>
            {
                new(Guid.NewGuid(), classeId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
                    1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null),
            };
            var repositoryCreneaux = new FakeCreneauEdtRepository(creneaux);

            var vm = new EmploiDuTempsViewModel(
                repositoryCreneaux, new FakeMatiereRepository(), new FakeEnseignantRepository(),
                new FakeClasseRepository(classes), new FakeAnneeScolaireRepository());

            for (var i = 0; i < 100 && !repositoryCreneaux.ObtenirCreneauxAppele; i++) await Task.Delay(10);
            for (var i = 0; i < 100 && vm.Reperes.Count == 0; i++) await Task.Delay(10);

            Assert.Equal("8h", vm.Reperes[0].Libelle);
            Assert.DoesNotContain(vm.Reperes, r => r.Libelle == "7h");
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>Reproduit le bug réel (revue d'équipe du 2026-10-05,
    /// RAPPORT.md) : la grille s'arrêtait à Colonnes[5] ("Samedi"), Dimanche
    /// était structurellement impossible à afficher — un créneau programmé
    /// un dimanche existait bien en base mais ne s'affichait jamais nulle
    /// part dans cet écran.</summary>
    [Fact]
    public async Task LaGrilleAffiche7ColonnesDimancheInclusEtLeCreneauDuDimancheSYAffiche()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test Utilisateur", []);
        try
        {
            var classeId = Guid.NewGuid();
            var classes = new List<ClasseApiDto>
            {
                new(classeId, "6ème A", Guid.NewGuid(), null, Guid.NewGuid(), null, CycleApi.College, TypeEnseignementApi.General, null),
            };
            var creneaux = new List<CreneauEdtApiDto>
            {
                new(Guid.NewGuid(), classeId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
                    7, TimeSpan.FromHours(9), TimeSpan.FromHours(10), null),
            };
            var repositoryCreneaux = new FakeCreneauEdtRepository(creneaux);

            var vm = new EmploiDuTempsViewModel(
                repositoryCreneaux, new FakeMatiereRepository(), new FakeEnseignantRepository(),
                new FakeClasseRepository(classes), new FakeAnneeScolaireRepository());

            for (var i = 0; i < 100 && !repositoryCreneaux.ObtenirCreneauxAppele; i++) await Task.Delay(10);
            for (var i = 0; i < 100 && vm.Colonnes.Count == 0; i++) await Task.Delay(10);

            Assert.Equal(7, vm.Colonnes.Count);
            Assert.Equal("Dimanche", vm.Colonnes[6].Libelle);
            Assert.Single(vm.Colonnes[6].Blocs);
            for (var i = 0; i < 6; i++) Assert.Empty(vm.Colonnes[i].Blocs);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>Export ajouté le 2026-10-05 (demande explicite, RAPPORT.md
    /// §57) : grille 7 jours (Lundi→Dimanche) × heures, le créneau placé à
    /// son jour/heure réel — jusqu'ici ce module n'avait aucune capacité
    /// d'export, le seul bouton "Exporter" resté inerte dans ce module.</summary>
    [Fact]
    public async Task ConstruireExportCsvPlaceLeCreneauALaBonneLigneEtALaBonneColonne()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test Utilisateur", []);
        try
        {
            var classeId = Guid.NewGuid();
            var classes = new List<ClasseApiDto>
            {
                new(classeId, "6ème A", Guid.NewGuid(), null, Guid.NewGuid(), null, CycleApi.College, TypeEnseignementApi.General, null),
            };
            var creneaux = new List<CreneauEdtApiDto>
            {
                new(Guid.NewGuid(), classeId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
                    3, TimeSpan.FromHours(10), TimeSpan.FromHours(11), "Salle 7"),
            };
            var repositoryCreneaux = new FakeCreneauEdtRepository(creneaux);

            var vm = new EmploiDuTempsViewModel(
                repositoryCreneaux, new FakeMatiereRepository(), new FakeEnseignantRepository(),
                new FakeClasseRepository(classes), new FakeAnneeScolaireRepository());

            for (var i = 0; i < 100 && !repositoryCreneaux.ObtenirCreneauxAppele; i++) await Task.Delay(10);
            for (var i = 0; i < 100 && vm.Colonnes.Count == 0; i++) await Task.Delay(10);

            var (nomFichier, contenu) = vm.ConstruireExportCsv();
            var texte = Encoding.UTF8.GetString(contenu).TrimStart('﻿');
            var lignes = texte.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

            Assert.EndsWith(".csv", nomFichier);
            Assert.Equal("Heure;Lundi;Mardi;Mercredi;Jeudi;Vendredi;Samedi;Dimanche", lignes[0]);

            var ligne10h = Assert.Single(lignes, l => l.StartsWith("10h-11h;"));
            var colonnes = ligne10h.Split(';');
            Assert.Contains("Salle 7", colonnes[3]); // Mercredi = jour 3 = 4ème colonne (index 3)
            Assert.Equal(string.Empty, colonnes[1]); // Lundi vide
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>Exporte l'emploi du temps de la classe du premier créneau pour les créneaux donnés
    /// et renvoie les lignes du CSV (en-tête comprise).</summary>
    private static async Task<string[]> ExporterAsync(params CreneauEdtApiDto[] creneaux)
    {
        var classeId = creneaux[0].ClasseId;
        var classes = new List<ClasseApiDto>
        {
            new(classeId, "6ème A", Guid.NewGuid(), null, Guid.NewGuid(), null, CycleApi.College, TypeEnseignementApi.General, null),
        };
        var repositoryCreneaux = new FakeCreneauEdtRepository(creneaux);

        var vm = new EmploiDuTempsViewModel(
            repositoryCreneaux, new FakeMatiereRepository(), new FakeEnseignantRepository(),
            new FakeClasseRepository(classes), new FakeAnneeScolaireRepository());

        for (var i = 0; i < 100 && !repositoryCreneaux.ObtenirCreneauxAppele; i++) await Task.Delay(10);
        for (var i = 0; i < 100 && vm.Colonnes.Count == 0; i++) await Task.Delay(10);

        var (_, contenu) = vm.ConstruireExportCsv();
        return Encoding.UTF8.GetString(contenu).TrimStart('﻿')
            .Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    }

    /// <summary>Point 8.6 de l'audit (« les données sont mélangées ») : l'export n'avait qu'une
    /// cellule par heure pleine et gardait un seul créneau par cellule (premier de la liste, non
    /// triée). Deux cours de 30 minutes dans la même heure : l'un disparaissait, et lequel
    /// dépendait de l'ordre de lecture en base.</summary>
    [Fact]
    public async Task ConstruireExportCsvGardeLesDeuxCoursQuiTombentDansLaMemeHeureEtLesRangeParHeure()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test Utilisateur", []);
        try
        {
            var classeId = Guid.NewGuid();
            // Donnés dans le désordre : le second cours de l'heure arrive en premier.
            var lignes = await ExporterAsync(
                new CreneauEdtApiDto(Guid.NewGuid(), classeId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
                    3, TimeSpan.FromHours(10.5), TimeSpan.FromHours(11), "Salle B"),
                new CreneauEdtApiDto(Guid.NewGuid(), classeId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
                    3, TimeSpan.FromHours(10), TimeSpan.FromHours(10.5), "Salle A"));

            var ligne10h = Assert.Single(lignes, l => l.StartsWith("10h-11h;"));
            var mercredi = ligne10h.Split(';')[3];

            Assert.Contains("Salle A", mercredi);
            Assert.Contains("Salle B", mercredi);
            Assert.True(mercredi.IndexOf("Salle A", StringComparison.Ordinal) < mercredi.IndexOf("Salle B", StringComparison.Ordinal),
                $"Les cours doivent être rangés par heure de début : {mercredi}");
            Assert.Contains("10h00-10h30", mercredi);
            Assert.Contains("10h30-11h00", mercredi);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>Un cours seul dans sa cellule garde l'affichage d'avant : pas de plage horaire à
    /// répéter quand rien n'est à départager.</summary>
    [Fact]
    public async Task ConstruireExportCsvNePrefixePasLHoraireQuandUnSeulCoursOccupeLaCellule()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test Utilisateur", []);
        try
        {
            var lignes = await ExporterAsync(
                new CreneauEdtApiDto(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
                    3, TimeSpan.FromHours(10), TimeSpan.FromHours(11), "Salle 7"));

            var mercredi = Assert.Single(lignes, l => l.StartsWith("10h-11h;")).Split(';')[3];

            Assert.DoesNotContain("10h00", mercredi);
            Assert.Contains("Salle 7", mercredi);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>Même plage que l'écran : la grille de l'écran commence à 8h, l'export ajoutait
    /// une ligne vide « 7h-8h » en tête alors qu'aucun cours n'y est placé.</summary>
    [Fact]
    public async Task ConstruireExportCsvCommenceA8hCommeLEcran()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test Utilisateur", []);
        try
        {
            var lignes = await ExporterAsync(
                new CreneauEdtApiDto(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
                    1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null));

            Assert.DoesNotContain(lignes, l => l.StartsWith("7h-8h;"));
            Assert.StartsWith("8h-9h;", lignes[1]);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public void ConstruireExportCsvSansSujetSelectionneNePlanteJamais()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test Utilisateur", []);
        try
        {
            var vm = new EmploiDuTempsViewModel(
                new FakeCreneauEdtRepository(), new FakeMatiereRepository(), new FakeEnseignantRepository(),
                new FakeClasseRepository(), new FakeAnneeScolaireRepository());

            var (nomFichier, contenu) = vm.ConstruireExportCsv();

            Assert.EndsWith(".csv", nomFichier);
            Assert.NotEmpty(contenu);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>Boutons d'écriture masqués sans le droit du service local (2026-10-30) : un compte qui consulte ne voit pas ce qu'il ne peut pas faire. Sans creneau_edt.modifier, un bloc reste affiché mais ne s'ouvre plus.</summary>
    [Fact]
    public void Creer_et_modifier_un_creneau_sont_masques_sans_leur_droit()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = new EmploiDuTempsViewModel(new FakeCreneauEdtRepository(), new FakeMatiereRepository(), new FakeEnseignantRepository(), new FakeClasseRepository(), new FakeAnneeScolaireRepository());
            Assert.False(vm.PeutCreerCreneau);
            Assert.False(vm.PeutModifierCreneau);

            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", [CodesPermission.CreneauEdtCreer, CodesPermission.CreneauEdtModifier]);
            vm = new EmploiDuTempsViewModel(new FakeCreneauEdtRepository(), new FakeMatiereRepository(), new FakeEnseignantRepository(), new FakeClasseRepository(), new FakeAnneeScolaireRepository());
            Assert.True(vm.PeutCreerCreneau);
            Assert.True(vm.PeutModifierCreneau);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Theory]
    [InlineData(82, true, true, true)]   // 1 h : matière / enseignant / horaire / salle
    [InlineData(68, true, true, true)]   // trois lignes : matière, enseignant, « horaire · salle »
    [InlineData(50, true, false, true)]  // l'enseignant part en premier : « horaire · salle » reste
    [InlineData(30, false, false, false)] // très court : la matière seule
    public void Bloc_garde_matiere_puis_horaire_puis_enseignant_puis_salle(double hauteur, bool horaire, bool sousTitre, bool salle)
    {
        var bloc = new BlocCreneauEdt(Guid.NewGuid(), 0, hauteur, "Français", "Abdoulaye Boubacar", "Salle 9", "#000000", "#FFFFFF", "#000000", "09h00 – 11h00");
        Assert.Equal((horaire, sousTitre, salle), (bloc.AfficherHoraire, bloc.AfficherSousTitre, bloc.AfficherSalle));
    }

    /// <summary>Capture de l'écran réel (1ère A) dans EDT_EXEMPLES, pour contrôle visuel.</summary>
    [Avalonia.Headless.XUnit.AvaloniaFact]
    public Task Capture_ecran_premiere_a() => CaptureAsync(semaine: false, "ecran-1ere-a.png");

    /// <summary>Même écran, emploi du temps par semaine (barre de navigation, jours datés).</summary>
    [Avalonia.Headless.XUnit.AvaloniaFact]
    public Task Capture_ecran_premiere_a_semaine() => CaptureAsync(semaine: true, "ecran-1ere-a-semaine.png");

    private static async Task CaptureAsync(bool semaine, string nom)
    {
        var dossier = Environment.GetEnvironmentVariable("EDT_EXEMPLES");
        if (dossier is null) return;
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test Utilisateur", [CodesPermission.CreneauEdtCreer, CodesPermission.CreneauEdtModifier]);
        try
        {
            var classe = Guid.NewGuid();
            var annee = Guid.NewGuid();
            var periode = semaine
                ? new PeriodeEdtApiDto(Guid.NewGuid(), classe, annee, Lundi16, Lundi16.AddDays(5), null)
                : new PeriodeEdtApiDto(Guid.NewGuid(), classe, annee, new DateTime(2026, 10, 1), new DateTime(2027, 6, 30), "Année entière");
            var periodes = new List<PeriodeEdtApiDto> { periode };
            if (semaine) periodes.Add(periode with { Id = Guid.NewGuid(), DateDebut = Lundi16.AddDays(7), DateFin = Lundi16.AddDays(12) });
            var matieres = new Dictionary<string, MatiereApiDto>();
            var profs = new Dictionary<string, EnseignantApiDto>();
            var creneaux = new List<CreneauEdtApiDto>();
            void C(string m, string prof, int j, int d, int f, string? salle)
            {
                var mat = matieres.TryGetValue(m, out var x) ? x : matieres[m] = new MatiereApiDto(Guid.NewGuid(), m, null);
                var parts = prof.Split(' ');
                var e = profs.TryGetValue(prof, out var y) ? y : profs[prof] = new EnseignantApiDto(Guid.NewGuid(), parts[0], parts[1], Guid.NewGuid(), true, null, null, null, null, null);
                creneaux.Add(new CreneauEdtApiDto(Guid.NewGuid(), classe, mat.Id, e.Id, annee, j, TimeSpan.FromHours(d), TimeSpan.FromHours(f), salle, periode.Id));
            }

            C("Sciences de la Vie et de la Terre", "Sahara Adamou", 1, 8, 9, null); C("Français", "Abdoulaye Boubacar", 1, 9, 11, "Salle 9");
            C("Physique-Chimie", "Balkissa Garba", 2, 9, 10, "Salle 62"); C("Sciences de la Vie et de la Terre", "Sahara Adamou", 2, 10, 11, null);
            C("Éducation Physique et Sportive", "Yahaya Moumouni", 3, 8, 9, null); C("Histoire-Géographie", "Seydou Sani", 3, 9, 10, "Salle 122");
            C("Mathématiques", "Zara Tahirou", 3, 10, 11, "Salle 4"); C("Histoire-Géographie", "Seydou Sani", 3, 11, 12, "Salle 5");
            C("Philosophie", "Rahila Adamou", 3, 14, 15, "Salle 21"); C("Physique-Chimie", "Balkissa Garba", 3, 15, 16, "Salle 23");
            C("Éducation Physique et Sportive", "Yahaya Moumouni", 4, 14, 15, null);
            C("Anglais", "Fati Seyni", 5, 8, 9, "Salle 7"); C("Mathématiques", "Zara Tahirou", 5, 9, 10, "Salle 2"); C("Français", "Abdoulaye Boubacar", 5, 10, 11, null);
            C("Mathématiques", "Zara Tahirou", 5, 11, 12, "Salle 17"); C("Anglais", "Fati Seyni", 5, 14, 15, "Salle 22"); C("Philosophie", "Rahila Adamou", 5, 15, 16, "Salle 21");
            C("Français", "Abdoulaye Boubacar", 6, 9, 10, null);

            var classes = new List<ClasseApiDto> { new(classe, "1ère A", Guid.NewGuid(), null, Guid.NewGuid(), null, CycleApi.Lycee, TypeEnseignementApi.General, null) };
            var vm = new EmploiDuTempsViewModel(new FakeCreneauEdtRepository(creneaux), new FakeMatiereRepository([.. matieres.Values]),
                new FakeEnseignantRepository([.. profs.Values]), new FakeClasseRepository(classes),
                new FakeAnneeScolaireRepository([new AnneeScolaireApiDto(annee, "2026-2027", new DateTime(2026, 10, 1), new DateTime(2027, 6, 30))]),
                servicePeriodes: new FakePeriodes(periodes)) { Aujourdhui = () => Lundi16.AddDays(2) };
            vm.DateAffichee = Lundi16.AddDays(2);
            for (var i = 0; i < 200 && vm.Colonnes.Count == 0; i++) { await Task.Delay(10); Avalonia.Threading.Dispatcher.UIThread.RunJobs(); }

            var fenetre = new Avalonia.Controls.Window { Width = 1500, Height = 1250, Content = new GenieSoft.Client.Views.EmploiDuTemps.EmploiDuTempsView { DataContext = vm } };
            fenetre.Show();
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            var image = fenetre.CaptureRenderedFrame()!;
            System.IO.Directory.CreateDirectory(dossier);
            image.Save(System.IO.Path.Combine(dossier, nom), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    // ---------- Périodes (semaine / année) ----------

    private static readonly Guid ClasseP = Guid.NewGuid();
    private static readonly Guid AnneeP = Guid.NewGuid();
    private static readonly DateTime Lundi16 = new(2026, 11, 16); // lundi 16/11 ; la semaine affichée en test commence là

    private static (EmploiDuTempsViewModel Vm, FakeCreneauEdtRepository Creneaux, FakePeriodes Periodes) Construire(
        List<PeriodeEdtApiDto> periodes, params (int Jour, Guid? Periode)[] cours)
    {
        var matiere = new MatiereApiDto(Guid.NewGuid(), "Sciences de la Vie et de la Terre", null);
        var prof = new EnseignantApiDto(Guid.NewGuid(), "Sahara", "Adamou", Guid.NewGuid(), true, null, null, null, null, null);
        var creneaux = new FakeCreneauEdtRepository(cours.Select(c => new CreneauEdtApiDto(Guid.NewGuid(), ClasseP, matiere.Id, prof.Id, AnneeP, c.Jour,
            TimeSpan.FromHours(8), TimeSpan.FromHours(9), "Salle 1", c.Periode)).ToList());
        var fakePeriodes = new FakePeriodes(periodes);
        var vm = new EmploiDuTempsViewModel(creneaux, new FakeMatiereRepository([matiere]), new FakeEnseignantRepository([prof]),
            new FakeClasseRepository([new ClasseApiDto(ClasseP, "6e A", Guid.NewGuid(), null, Guid.NewGuid(), null, CycleApi.Lycee, TypeEnseignementApi.General, null)]),
            new FakeAnneeScolaireRepository([new AnneeScolaireApiDto(AnneeP, "2026-2027", new DateTime(2026, 10, 1), new DateTime(2027, 6, 30))]),
            servicePeriodes: fakePeriodes) { Aujourdhui = () => Lundi16.AddDays(2) };
        vm.DateAffichee = Lundi16.AddDays(2);
        return (vm, creneaux, fakePeriodes);
    }

    private sealed class FakeOrganisation(bool? hebdomadaire) : IServiceOrganisationEdt
    {
        public Task<bool?> ObtenirAsync(CancellationToken ct) => Task.FromResult(hebdomadaire);
        public Task DefinirAsync(bool valeur, CancellationToken ct) => throw new NotSupportedException();
    }

    /// <summary>Comme <see cref="Construire"/>, avec le réglage de l'école (Paramètres › Académique › Règles, RAPPORT.md §163).</summary>
    private static EmploiDuTempsViewModel ConstruireRegle(bool hebdomadaire, List<PeriodeEdtApiDto> periodes, params (int Jour, Guid? Periode)[] cours)
    {
        var matiere = new MatiereApiDto(Guid.NewGuid(), "Mathématiques", null);
        var prof = new EnseignantApiDto(Guid.NewGuid(), "Zara", "Tahirou", Guid.NewGuid(), true, null, null, null, null, null);
        var creneaux = new FakeCreneauEdtRepository(cours.Select(c => new CreneauEdtApiDto(Guid.NewGuid(), ClasseP, matiere.Id, prof.Id, AnneeP, c.Jour,
            TimeSpan.FromHours(8), TimeSpan.FromHours(9), "Salle 1", c.Periode)).ToList());
        var vm = new EmploiDuTempsViewModel(creneaux, new FakeMatiereRepository([matiere]), new FakeEnseignantRepository([prof]),
            new FakeClasseRepository([new ClasseApiDto(ClasseP, "6e A", Guid.NewGuid(), null, Guid.NewGuid(), null, CycleApi.Lycee, TypeEnseignementApi.General, null)]),
            new FakeAnneeScolaireRepository([new AnneeScolaireApiDto(AnneeP, "2026-2027", new DateTime(2026, 10, 1), new DateTime(2027, 6, 30))]),
            servicePeriodes: new FakePeriodes(periodes), serviceOrganisation: new FakeOrganisation(hebdomadaire)) { Aujourdhui = () => Lundi16.AddDays(2) };
        vm.DateAffichee = Lundi16.AddDays(2);
        return vm;
    }

    [Fact]
    public void Regle_toute_l_annee_montre_la_grille_de_l_annee_sans_semaines_ni_gestion_de_periodes()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", [CodesPermission.CreneauEdtCreer, CodesPermission.CreneauEdtModifier]);
        try
        {
            var semaine = Semaine(Lundi16);
            var vm = ConstruireRegle(false, [semaine], (1, null), (2, semaine.Id));
            Assert.False(vm.AfficherNavigation);
            Assert.Equal("Emploi du temps de l'année", vm.TitreEcran);
            Assert.Equal(1, vm.Colonnes.Sum(c => c.Blocs.Count)); // le cours de la semaine personnalisée est masqué
            Assert.False(vm.PeutGererPeriodes); // « Nouvelle période » ne peut plus faire basculer l'écran
            Assert.Equal(6, vm.Colonnes.Count); // dimanche vide masqué
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void Regle_chaque_semaine_montre_la_semaine_personnalisee_sinon_le_modele_de_l_annee()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", [CodesPermission.CreneauEdtCreer, CodesPermission.CreneauEdtModifier]);
        try
        {
            var semaine = Semaine(Lundi16);
            var vm = ConstruireRegle(true, [semaine], (1, null), (2, semaine.Id));
            Assert.True(vm.AfficherNavigation);
            Assert.Equal("Semaine du 16 au 21 novembre 2026", vm.LibellePeriode);
            Assert.Equal([2], vm.Colonnes.SelectMany(c => c.Blocs.Select(_ => vm.Colonnes.IndexOf(c) + 1)));
            Assert.False(vm.SuitLeModeleDeLAnnee);

            vm.PeriodeSuivanteCommand.Execute(null); // semaine non personnalisée : le modèle de l'année
            Assert.Equal([1], vm.Colonnes.SelectMany(c => c.Blocs.Select(_ => vm.Colonnes.IndexOf(c) + 1)));
            Assert.True(vm.SuitLeModeleDeLAnnee);
            Assert.True(vm.PeutGererPeriodes);
            Assert.Equal("Personnaliser cette semaine", vm.LibelleNouvellePeriode);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void Un_cours_de_l_annee_ne_gene_pas_la_semaine_personnalisee_de_sa_classe_mais_gene_les_autres_classes()
    {
        var classeA = Guid.NewGuid();
        var classeB = Guid.NewGuid();
        var ecole = Guid.NewGuid();
        var annee = new GenieSoft.Domain.Entities.PeriodeEdt(ecole, classeA, AnneeP, new DateTime(2026, 9, 1), new DateTime(2027, 6, 30), "Année entière");
        var semaineA = new GenieSoft.Domain.Entities.PeriodeEdt(ecole, classeA, AnneeP, Lundi16, Lundi16.AddDays(5), null);
        var anneeB = new GenieSoft.Domain.Entities.PeriodeEdt(ecole, classeB, AnneeP, new DateTime(2026, 9, 1), new DateTime(2027, 6, 30), "Année entière");
        var periodes = new[] { annee, semaineA, anneeB }.ToDictionary(p => p.Id);

        // Classe A : son cours de l'année est remplacé par la semaine personnalisée → pas de conflit (ni à la reprise d'une semaine).
        Assert.False(ServiceCreneauxEdtLocal.ActifsEnMemeTemps(periodes, semaineA.Id, classeA, annee.Id, classeA));
        Assert.False(ServiceCreneauxEdtLocal.ActifsEnMemeTemps(periodes, null, classeA, semaineA.Id, classeA));
        // Classe B n'a pas personnalisé cette semaine : son cours de l'année a lieu → conflit possible (même enseignant, même salle).
        Assert.True(ServiceCreneauxEdtLocal.ActifsEnMemeTemps(periodes, semaineA.Id, classeA, anneeB.Id, classeB));
        // Deux cours de l'année : toujours en même temps.
        Assert.True(ServiceCreneauxEdtLocal.ActifsEnMemeTemps(periodes, annee.Id, classeA, anneeB.Id, classeB));
    }

    [Fact]
    public void Regle_toute_l_annee_propose_de_reprendre_une_semaine_quand_la_classe_n_a_que_des_semaines()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", [CodesPermission.CreneauEdtCreer, CodesPermission.CreneauEdtModifier]);
        try
        {
            var s1 = Semaine(Lundi16);
            var s2 = Semaine(Lundi16.AddDays(7));
            var vm = ConstruireRegle(false, [s1, s2], (1, s1.Id), (3, s2.Id));
            Assert.True(vm.PeutReprendreSemaine);
            Assert.Contains("23", vm.LibelleReprendreSemaine); // la plus récente
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    private static PeriodeEdtApiDto Semaine(DateTime lundi) => new(Guid.NewGuid(), ClasseP, AnneeP, lundi, lundi.AddDays(5), null);

    [Fact]
    public void Annee_unique_affiche_l_annee_sans_navigation_ni_dates()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var annee = new PeriodeEdtApiDto(Guid.NewGuid(), ClasseP, AnneeP, new DateTime(2026, 10, 1), new DateTime(2027, 6, 30), "Année entière");
            var (vm, _, _) = Construire([annee], (1, annee.Id), (2, null));
            Assert.False(vm.AfficherNavigation);
            Assert.Equal("Année 2026-2027", vm.LibellePeriode);
            Assert.Equal("Lundi", vm.Colonnes[0].Libelle);
            Assert.Equal(2, vm.Colonnes.Sum(c => c.Blocs.Count));
            Assert.False(vm.SemaineSansEmploiDuTemps);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void Navigation_de_semaine_en_semaine_avec_jours_dates()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var s1 = Semaine(Lundi16);
            var s2 = Semaine(Lundi16.AddDays(7));
            var (vm, _, _) = Construire([s1, s2], (1, s1.Id), (2, s2.Id), (3, s2.Id));
            Assert.True(vm.AfficherNavigation);
            Assert.Equal("Semaine du 16 au 21 novembre 2026", vm.LibellePeriode);
            Assert.Equal("Lundi 16/11", vm.Colonnes[0].Libelle);
            Assert.True(vm.Colonnes[2].EstAujourdhui);
            Assert.Single(vm.Colonnes.SelectMany(c => c.Blocs));

            vm.PeriodeSuivanteCommand.Execute(null);
            Assert.Equal("Semaine du 23 au 28 novembre 2026", vm.LibellePeriode);
            Assert.Equal(2, vm.Colonnes.Sum(c => c.Blocs.Count));
            Assert.False(vm.Colonnes.Any(c => c.EstAujourdhui));

            vm.CetteSemaineCommand.Execute(null);
            Assert.Equal(s1.Id, vm.PeriodeAffichee?.Id);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Semaine_vide_propose_de_recopier_la_semaine_precedente()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", [CodesPermission.CreneauEdtCreer]);
        try
        {
            var s1 = Semaine(Lundi16);
            var (vm, _, periodes) = Construire([s1, Semaine(Lundi16.AddDays(-7))], (1, s1.Id));
            vm.PeriodeSuivanteCommand.Execute(null);
            Assert.True(vm.SemaineSansEmploiDuTemps);
            Assert.Empty(vm.Colonnes.SelectMany(c => c.Blocs));
            Assert.True(vm.PeutCreerDepuisSemainePrecedente);

            await vm.CreerDepuisSemainePrecedenteCommand.ExecuteAsync(null);

            Assert.Equal([s1.Id], periodes.Dupliquees);
            Assert.False(vm.SemaineSansEmploiDuTemps);
            Assert.Equal(Lundi16.AddDays(7), vm.PeriodeAffichee?.DateDebut);
            Assert.Equal("L'emploi du temps de la semaine précédente a été recopié sur cette semaine.", vm.MessageConfirmation);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Cours_copie_dans_la_grille_reste_rattache_a_la_periode_affichee()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", [CodesPermission.CreneauEdtCreer]);
        try
        {
            var s1 = Semaine(Lundi16);
            var s2 = Semaine(Lundi16.AddDays(7));
            // Le cours du mardi de la semaine 2 ne gêne pas la copie du lundi vers le mardi de la semaine 1.
            var (vm, creneaux, _) = Construire([s1, s2], (1, s1.Id), (2, s2.Id));
            await vm.DupliquerJourCommand.ExecuteAsync(new CibleDuplicationJour(1, 2, "Mardi"));
            Assert.Equal(s1.Id, Assert.Single(creneaux.Crees).PeriodeEdtId);
            Assert.True(vm.PeutDupliquerVersSuivante);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void Ecran_abrege_les_matieres_longues_et_la_legende_garde_le_nom_complet()
    {
        var bloc = new BlocCreneauEdt(Guid.NewGuid(), 0, 82, "Sciences de la Vie et de la Terre", "", null, "#000000", "#FFFFFF", "#000000", "");
        Assert.Equal("SVT", bloc.MatiereAbregee);
        Assert.Equal(1, bloc.LignesMatiere);
        Assert.Equal(2, (bloc with { Hauteur = 166 }).LignesMatiere);
        Assert.Equal("SVT : Sciences de la Vie et de la Terre", new LigneLegendeEdt("Sciences de la Vie et de la Terre", "", 1, "#000000").MatiereAffichee);
    }

    // ── Bug du 2026-12-22 (Travail 24c) : après « Préparer 2027-2028 », la 3ème A de l'année préparée porte le même nom ──

    private static readonly AnneeScolaireApiDto AnneeEnCours = new(Guid.NewGuid(), "2026-2027", DateTime.Today.AddMonths(-2), DateTime.Today.AddMonths(7));
    private static readonly AnneeScolaireApiDto AnneePreparee = new(Guid.NewGuid(), "2027-2028", DateTime.Today.AddMonths(10), DateTime.Today.AddMonths(19), "EnPreparation");
    private static readonly ClasseApiDto TroisiemeA = new(Guid.NewGuid(), "3ème A", Guid.NewGuid(), null, AnneeEnCours.Id, null, CycleApi.College, TypeEnseignementApi.General, null);
    private static readonly ClasseApiDto TroisiemeAPreparee = TroisiemeA with { Id = Guid.NewGuid(), AnneeScolaireId = AnneePreparee.Id };

    /// <summary>Un même enseignant : lundi en 3ème A (2026-2027), mardi dans sa copie préparée (2027-2028). 2026-2027 est affichée.</summary>
    private static EmploiDuTempsViewModel ConstruireDeuxAnnees()
    {
        AnneeActive.Definir([AnneeEnCours, AnneePreparee], DateTime.Today);
        var matiere = new MatiereApiDto(Guid.NewGuid(), "Mathématiques", null);
        var prof = new EnseignantApiDto(Guid.NewGuid(), "Zara", "Tahirou", Guid.NewGuid(), true, null, null, null, null, null);
        var creneaux = new FakeCreneauEdtRepository([
            new(Guid.NewGuid(), TroisiemeA.Id, matiere.Id, prof.Id, AnneeEnCours.Id, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null),
            new(Guid.NewGuid(), TroisiemeAPreparee.Id, matiere.Id, prof.Id, AnneePreparee.Id, 2, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null)]);
        return new EmploiDuTempsViewModel(creneaux, new FakeMatiereRepository([matiere]), new FakeEnseignantRepository([prof]),
            new FakeClasseRepository([TroisiemeA, TroisiemeAPreparee]), new FakeAnneeScolaireRepository([AnneeEnCours, AnneePreparee]));
    }

    [Fact]
    public void Apres_la_preparation_de_l_annee_suivante_seules_la_classe_et_les_cours_de_l_annee_affichee_apparaissent()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var vm = ConstruireDeuxAnnees();
            Assert.Equal(TroisiemeA.Id, Assert.Single(vm.Sujets).Id); // une seule 3ème A

            vm.BasculerModeEnseignantCommand.Execute(null);
            Assert.Equal([1], vm.Colonnes.SelectMany(c => c.Blocs.Select(_ => vm.Colonnes.IndexOf(c) + 1))); // pas le cours de 2027-2028 (mardi)
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void La_classe_d_un_eleve_inscrit_dans_une_autre_annee_dit_quelle_annee_choisir_au_lieu_d_une_grille_vide()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            ContexteEmploiDuTempsClasse.Prochain = (TroisiemeAPreparee.Id, TroisiemeAPreparee.Nom); // « Voir l'emploi du temps » d'une fiche élève

            var vm = ConstruireDeuxAnnees();

            Assert.Null(vm.SujetSelectionne);
            Assert.Equal("La classe 3ème A appartient à 2027-2028 : choisissez cette année dans la barre latérale pour voir son emploi du temps.", vm.MessageProbleme);
        }
        finally { SessionUtilisateur.Fermer(); }
    }
}
