using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.EmploiDuTemps;
using GenieSoft.Client.Views.EmploiDuTemps;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Point 8.4 de l'audit (« Dupliquer ce jour vers… » : chaque cours devait être recréé à la main,
/// jour par jour) et Points 8.3 / 8.5 (le conflit n'apparaissait que dans la modale : la grille
/// elle-même n'en disait rien). La duplication passe par la même vérification de disponibilité
/// que la modale (Point 8.1).
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class EmploiDuTempsDuplicationEtConflitsTests : IDisposable
{
    public EmploiDuTempsDuplicationEtConflitsTests() =>
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test Utilisateur", []);

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly Guid Annee = Guid.NewGuid();
    private static readonly Guid ClasseA = Guid.NewGuid();
    private static readonly Guid ClasseB = Guid.NewGuid();
    private static readonly Guid Maths = Guid.NewGuid();
    private static readonly Guid Francais = Guid.NewGuid();
    private static readonly Guid Fatouma = Guid.NewGuid();
    private static readonly Guid Moussa = Guid.NewGuid();

    private sealed class DepotCreneaux(List<CreneauEdtApiDto> creneaux) : ICreneauEdtRepository
    {
        public List<CreerCreneauApiRequest> Creations { get; } = [];
        public Func<CreerCreneauApiRequest, Exception?>? Refus { get; set; }

        public Task<IReadOnlyList<CreneauEdtApiDto>> ObtenirCreneauxAsync(Guid? classeId, Guid? enseignantId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<CreneauEdtApiDto>>(creneaux.ToList());

        public Task<Guid> CreerCreneauAsync(CreerCreneauApiRequest requete, CancellationToken ct)
        {
            if (Refus?.Invoke(requete) is { } erreur) throw erreur;

            Creations.Add(requete);
            var id = Guid.NewGuid();
            creneaux.Add(new CreneauEdtApiDto(id, requete.ClasseId, requete.MatiereId, requete.EnseignantId, requete.AnneeScolaireId,
                requete.JourSemaine, requete.HeureDebut, requete.HeureFin, requete.Salle));
            return Task.FromResult(id);
        }

        public Task ModifierCreneauAsync(Guid creneauId, ModifierCreneauApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverCreneauAsync(Guid creneauId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class DepotMatieres : IMatiereRepository
    {
        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<MatiereApiDto>>([new(Maths, "Mathématiques", "MATH"), new(Francais, "Français", "FR")]);
        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
        public Task ReactiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class DepotEnseignants : IEnseignantRepository
    {
        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<EnseignantApiDto>>(
            [
                new(Fatouma, "Fatouma", "Oumarou", Guid.NewGuid(), true, null, null, null, null, null),
                new(Moussa, "Moussa", "Diallo", Guid.NewGuid(), true, null, null, null, null, null),
            ]);
        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class DepotClasses : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<ClasseApiDto>>(
            [
                new(ClasseA, "6ème A", Guid.NewGuid(), null, Annee, null, CycleApi.College, TypeEnseignementApi.General, null),
                new(ClasseB, "6ème B", Guid.NewGuid(), null, Annee, null, CycleApi.College, TypeEnseignementApi.General, null),
            ]);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException();
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class DepotAnnees : IAnneeScolaireRepository
    {
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>([new(Annee, "2026-2027", DateTime.UtcNow, DateTime.UtcNow.AddMonths(9))]);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
    }

    private static CreneauEdtApiDto Cours(Guid classe, Guid matiere, Guid enseignant, int jour, double debut, double fin, string? salle = null) =>
        new(Guid.NewGuid(), classe, matiere, enseignant, Annee, jour, TimeSpan.FromHours(debut), TimeSpan.FromHours(fin), salle);

    private static async Task<(EmploiDuTempsViewModel Vm, DepotCreneaux Depot)> OuvrirAsync(params CreneauEdtApiDto[] creneaux)
    {
        var depot = new DepotCreneaux([.. creneaux]);
        var vm = new EmploiDuTempsViewModel(depot, new DepotMatieres(), new DepotEnseignants(), new DepotClasses(), new DepotAnnees());
        for (var i = 0; i < 200 && (vm.EstChargement || vm.Colonnes.Count == 0); i++) await Task.Delay(10);
        return (vm, depot);
    }

    private static CibleDuplicationJour Cible(EmploiDuTempsViewModel vm, int source, int cible) =>
        vm.Colonnes[source - 1].Cibles.Single(c => c.Cible == cible);

    // ---- 8.4 : Dupliquer ce jour vers… ------------------------------------------------------

    [Fact]
    public async Task Dupliquer_un_jour_copie_chaque_cours_vers_le_jour_choisi()
    {
        var (vm, depot) = await OuvrirAsync(
            Cours(ClasseA, Maths, Fatouma, 1, 8, 9, "B1"),
            Cours(ClasseA, Francais, Moussa, 1, 9, 10),
            Cours(ClasseA, Maths, Fatouma, 1, 10, 11, "B1"));

        await vm.DupliquerJourCommand.ExecuteAsync(Cible(vm, 1, 2));

        Assert.Equal(3, depot.Creations.Count);
        Assert.All(depot.Creations, c =>
        {
            Assert.Equal(2, c.JourSemaine);
            Assert.Equal(ClasseA, c.ClasseId);
            Assert.Equal(Annee, c.AnneeScolaireId);
        });
        Assert.Equal(
            new[] { (Maths, Fatouma, 8.0, 9.0, "B1"), (Francais, Moussa, 9.0, 10.0, (string?)null), (Maths, Fatouma, 10.0, 11.0, "B1") },
            depot.Creations.OrderBy(c => c.HeureDebut)
                .Select(c => (c.MatiereId, c.EnseignantId, c.HeureDebut.TotalHours, c.HeureFin.TotalHours, c.Salle)).ToArray());
        Assert.Equal("3 cours copiés de lundi vers mardi.", vm.MessageConfirmation);
        Assert.Null(vm.MessageProbleme);
        Assert.Equal(3, vm.Colonnes[0].Blocs.Count);   // le lundi n'a pas bougé
        Assert.Equal(3, vm.Colonnes[1].Blocs.Count);   // le mardi les affiche
    }

    [Fact]
    public async Task Un_cours_qui_entre_en_conflit_sur_le_jour_cible_est_ignore_et_explique()
    {
        var (vm, depot) = await OuvrirAsync(
            Cours(ClasseA, Maths, Fatouma, 1, 8, 9),
            Cours(ClasseA, Francais, Moussa, 1, 9, 10),
            Cours(ClasseA, Francais, Moussa, 2, 8, 9));   // le mardi, la classe a déjà cours de 8h à 9h

        await vm.DupliquerJourCommand.ExecuteAsync(Cible(vm, 1, 2));

        var copie = Assert.Single(depot.Creations);
        Assert.Equal(Francais, copie.MatiereId);
        Assert.Equal("1 cours copié de lundi vers mardi.", vm.MessageConfirmation);
        Assert.Equal(
            "1 cours non copié : Mathématiques (8h00 à 9h00) — Cette classe a déjà un cours mardi de 8h00 à 9h00.",
            vm.MessageProbleme);
    }

    [Fact]
    public async Task Dupliquer_deux_fois_le_meme_jour_ne_cree_aucun_doublon()
    {
        var (vm, depot) = await OuvrirAsync(
            Cours(ClasseA, Maths, Fatouma, 1, 8, 9),
            Cours(ClasseA, Francais, Moussa, 1, 9, 10));

        await vm.DupliquerJourCommand.ExecuteAsync(Cible(vm, 1, 2));
        await vm.DupliquerJourCommand.ExecuteAsync(Cible(vm, 1, 2));

        Assert.Equal(2, depot.Creations.Count);
        Assert.Null(vm.MessageConfirmation);
        Assert.StartsWith("Aucun cours copié de lundi vers mardi. 2 cours non copiés : ", vm.MessageProbleme);
    }

    [Fact]
    public async Task En_mode_enseignant_seuls_les_cours_de_l_enseignant_sont_copies()
    {
        var (vm, depot) = await OuvrirAsync(
            Cours(ClasseA, Maths, Fatouma, 1, 8, 9),
            Cours(ClasseB, Maths, Fatouma, 1, 9, 10),
            Cours(ClasseA, Francais, Moussa, 1, 10, 11));
        vm.BasculerModeEnseignantCommand.Execute(null);
        vm.SujetSelectionne = vm.Sujets.First(s => s.Id == Fatouma);

        await vm.DupliquerJourCommand.ExecuteAsync(Cible(vm, 1, 3));

        Assert.Equal(2, depot.Creations.Count);
        Assert.All(depot.Creations, c =>
        {
            Assert.Equal(Fatouma, c.EnseignantId);
            Assert.Equal(3, c.JourSemaine);
        });
        Assert.Equal(new[] { ClasseA, ClasseB }, depot.Creations.OrderBy(c => c.HeureDebut).Select(c => c.ClasseId).ToArray());
        Assert.Equal("2 cours copiés de lundi vers mercredi.", vm.MessageConfirmation);
    }

    [Fact]
    public async Task Un_refus_du_service_n_arrete_pas_la_duplication_et_est_signale()
    {
        var (vm, depot) = await OuvrirAsync(
            Cours(ClasseA, Maths, Fatouma, 1, 8, 9),
            Cours(ClasseA, Francais, Moussa, 1, 9, 10),
            Cours(ClasseA, Maths, Fatouma, 1, 10, 11));
        depot.Refus = r => r.MatiereId == Francais ? new DomainException("La salle est fermée ce jour-là.") : null;

        await vm.DupliquerJourCommand.ExecuteAsync(Cible(vm, 1, 2));

        Assert.Equal(2, depot.Creations.Count);
        Assert.Equal("2 cours copiés de lundi vers mardi.", vm.MessageConfirmation);
        Assert.Equal("1 cours non copié : Français (9h00 à 10h00) — La salle est fermée ce jour-là.", vm.MessageProbleme);
    }

    [Fact]
    public async Task Dupliquer_un_jour_sans_cours_le_dit_sans_rien_creer()
    {
        var (vm, depot) = await OuvrirAsync(Cours(ClasseA, Maths, Fatouma, 2, 8, 9));

        await vm.DupliquerJourCommand.ExecuteAsync(Cible(vm, 1, 3));

        Assert.Empty(depot.Creations);
        Assert.Null(vm.MessageConfirmation);
        Assert.Equal("Il n'y a aucun cours le lundi à copier.", vm.MessageProbleme);
    }

    [Fact]
    public async Task La_selection_survit_au_rechargement_qui_suit_une_duplication()
    {
        var (vm, _) = await OuvrirAsync(Cours(ClasseB, Maths, Fatouma, 1, 8, 9));
        vm.SujetSelectionne = vm.Sujets.First(s => s.Id == ClasseB);

        await vm.DupliquerJourCommand.ExecuteAsync(Cible(vm, 1, 2));

        Assert.Equal(ClasseB, vm.SujetSelectionne?.Id);
        Assert.Single(vm.Colonnes[1].Blocs);
    }

    [Fact]
    public async Task Chaque_colonne_propose_les_six_autres_jours_comme_cibles()
    {
        var (vm, _) = await OuvrirAsync(Cours(ClasseA, Maths, Fatouma, 1, 8, 9));

        Assert.Equal(
            new[] { "Mardi", "Mercredi", "Jeudi", "Vendredi", "Samedi", "Dimanche" },
            vm.Colonnes[0].Cibles.Select(c => c.Libelle).ToArray());
        Assert.Equal(
            new[] { "Lundi", "Mardi", "Jeudi", "Vendredi", "Samedi", "Dimanche" },
            vm.Colonnes[2].Cibles.Select(c => c.Libelle).ToArray());
        Assert.All(vm.Colonnes[2].Cibles, c => Assert.Equal(3, c.Source));
    }

    // ---- 8.3 / 8.5 : conflit visible sur la grille ----------------------------------------------

    [Fact]
    public async Task Un_cours_en_conflit_est_marque_sur_la_grille_avec_la_raison()
    {
        var (vm, _) = await OuvrirAsync(
            Cours(ClasseA, Maths, Fatouma, 1, 8, 9),      // Fatouma est aussi en 6ème B au même moment
            Cours(ClasseB, Francais, Fatouma, 1, 8, 9),
            Cours(ClasseA, Francais, Moussa, 1, 9, 10));  // sans problème

        var blocs = vm.Colonnes[0].Blocs.OrderBy(b => b.Top).ToList();

        Assert.True(blocs[0].AConflit);
        Assert.Equal("Cet enseignant a déjà un cours lundi de 8h00 à 9h00.", blocs[0].InfoConflit);
        Assert.False(blocs[1].AConflit);
        Assert.Null(blocs[1].InfoConflit);
        Assert.Equal(
            "1 cours de cet emploi du temps est en conflit avec un autre (bordure rouge). Ouvrez-le pour le corriger.",
            vm.AvertissementConflits);
    }

    [Fact]
    public async Task Sans_conflit_aucun_avertissement_n_est_affiche()
    {
        var (vm, _) = await OuvrirAsync(
            Cours(ClasseA, Maths, Fatouma, 1, 8, 9),
            Cours(ClasseB, Francais, Moussa, 1, 8, 9));

        Assert.All(vm.Colonnes.SelectMany(c => c.Blocs), b => Assert.False(b.AConflit));
        Assert.Null(vm.AvertissementConflits);
    }

    // ---- Rendu : la hauteur d'un cours suit sa durée -------------------------------------------

    /// <summary>Le thème de Button impose une hauteur de contrôle (36 px) : chaque cours de la grille
    /// était coupé à cette hauteur, qu'il dure une heure ou deux, et sa 3e ligne (la plage horaire)
    /// était tronquée. Le bloc doit prendre la hauteur de son horaire (84 px par heure, moins 2).</summary>
    [AvaloniaFact]
    public async Task Un_cours_de_deux_heures_est_dessine_deux_fois_plus_haut_qu_un_cours_d_une_heure()
    {
        // La vue crée d'elle-même un ViewModel par défaut : hors session pour qu'il ne lise rien.
        SessionUtilisateur.Fermer();
        var vue = new EmploiDuTempsView();
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test Utilisateur", []);
        var (vm, _) = await OuvrirAsync(
            Cours(ClasseA, Maths, Fatouma, 1, 8, 9),
            Cours(ClasseA, Francais, Moussa, 2, 8, 10));
        vue.DataContext = vm;

        var fenetre = new Window { Width = 1400, Height = 900, Content = vue };
        try
        {
            fenetre.Show();
            Dispatcher.UIThread.RunJobs();
            await Task.Delay(100);
            Dispatcher.UIThread.RunJobs();

            var hauteurs = vue.GetVisualDescendants().OfType<Border>()
                .Where(b => b.Classes.Contains("bloc-creneau"))
                .Select(b => b.Bounds.Height)
                .OrderBy(h => h)
                .ToArray();

            Assert.Equal(2, hauteurs.Length);
            Assert.InRange(hauteurs[0], 70, 84);     // une heure ≈ 80 px, pas 33
            Assert.InRange(hauteurs[1], 150, 168);   // deux heures ≈ 164 px
        }
        finally
        {
            fenetre.Content = null;
            fenetre.Close();
        }
    }
}
