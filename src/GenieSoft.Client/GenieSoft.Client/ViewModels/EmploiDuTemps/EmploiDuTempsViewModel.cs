using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.EmploiDuTemps;

/// <summary>
/// Alimente EmploiDuTempsView : l'emploi du temps réel d'une classe,
/// retravaillé le 2026-09-20 pour remplacer les données figées de la
/// première transcription (emploi-du-temps.html, tâche F1, 3ème A) par de
/// vraies données — GET /api/creneaux-edt?classeId= (entité CreneauEdt)
/// existait déjà côté Api, seulement sans repository client (voir
/// ICreneauEdtRepository).
///
/// La classe à afficher vient de ContexteEmploiDuTempsClasse.Prochain, posé
/// par ClassesListeViewModel/ClassesFicheViewModel ("Emploi du temps" du
/// menu "…" ou de la carte latérale) — même patron que ContexteFicheEleve.
///
/// Rendu retravaillé en profondeur, pas seulement recâblé : le tableau fixe
/// 6 colonnes × 6 lignes de la transcription d'origine suppose un horaire
/// connu à l'avance (mêmes créneaux chaque jour, 5 jours) — un vrai emploi
/// du temps de classe n'a aucune de ces garanties (nombre de créneaux et de
/// jours variable). Remplacé par une liste de journées (Jours), chacune
/// listant ses créneaux triés par heure de début — un ItemsControl imbriqué
/// plutôt qu'un Grid littéral, seule structure capable de représenter un
/// horaire réel de forme arbitraire.
/// </summary>
public sealed partial class EmploiDuTempsViewModel : ViewModelBase
{
    private static readonly string[] LibellesJours = ["Lundi", "Mardi", "Mercredi", "Jeudi", "Vendredi", "Samedi", "Dimanche"];

    private readonly ICreneauEdtRepository _serviceCreneaux;
    private readonly IMatiereRepository _serviceMatieres;
    private readonly IEnseignantRepository _serviceEnseignants;
    private readonly (System.Guid ClasseId, string ClasseNom)? _classe;

    public string NomAffiche { get; }

    /// <summary>Fil d'Ariane (emploi-du-temps.html:78-82). Le premier maillon
    /// ("Classes") navigue vers classes.html dans la maquette ; la vraie
    /// navigation entre écrans est hors périmètre de cette phase, donc
    /// EstCourant=false suffit à lui donner le style "lien" sans jamais rien
    /// déclencher au clic — voir Controls/Breadcrumb.cs.</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(AErreur))]
    public partial string? ErreurChargement { get; set; }

    public bool EstPret => !EstChargement && ErreurChargement is null;
    public bool AErreur => ErreurChargement is not null;

    public ObservableCollection<JourEdt> Jours { get; } = [];

    public EmploiDuTempsViewModel() : this(new ServiceCreneauxEdt(), new ServiceMatieres(), new ServiceEnseignants())
    {
    }

    public EmploiDuTempsViewModel(ICreneauEdtRepository serviceCreneaux, IMatiereRepository serviceMatieres, IEnseignantRepository serviceEnseignants)
    {
        _serviceCreneaux = serviceCreneaux;
        _serviceMatieres = serviceMatieres;
        _serviceEnseignants = serviceEnseignants;

        _classe = ContexteEmploiDuTempsClasse.Prochain;
        ContexteEmploiDuTempsClasse.Prochain = null;

        NomAffiche = _classe?.ClasseNom ?? "3ème A";
        FilAriane =
        [
            new("Classes", false),
            new("Emploi du temps", true),
        ];

        _ = ChargerAsync();
    }

    private async Task ChargerAsync()
    {
        EstChargement = true;
        ErreurChargement = null;

        if (_classe is null)
        {
            ErreurChargement = "Aucune classe sélectionnée — ouvrez cet écran depuis « Emploi du temps » sur une classe.";
            EstChargement = false;
            return;
        }

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Vous devez être connecté pour consulter l'emploi du temps.";
            EstChargement = false;
            return;
        }

        try
        {
            var ct = CancellationToken.None;
            var tacheCreneaux = _serviceCreneaux.ObtenirCreneauxAsync(_classe.Value.ClasseId, null, ct);
            var tacheMatieres = _serviceMatieres.ObtenirMatieresAsync(ct);
            var tacheEnseignants = _serviceEnseignants.ObtenirEnseignantsAsync(ct);
            await Task.WhenAll(tacheCreneaux, tacheMatieres, tacheEnseignants);

            var nomsMatieres = tacheMatieres.Result.ToDictionary(m => m.Id, m => m.Nom);
            var nomsEnseignants = tacheEnseignants.Result.ToDictionary(e => e.Id, e => $"{e.Prenom} {e.Nom}");

            Jours.Clear();
            var parJour = tacheCreneaux.Result
                .GroupBy(c => c.JourSemaine)
                .OrderBy(g => g.Key);

            foreach (var groupe in parJour)
            {
                var libelle = groupe.Key is >= 1 and <= 7 ? LibellesJours[groupe.Key - 1] : $"Jour {groupe.Key}";
                var creneaux = groupe
                    .OrderBy(c => c.HeureDebut)
                    .Select(c => new CreneauLigne(
                        $"{c.HeureDebut:hh\\hmm} – {c.HeureFin:hh\\hmm}",
                        nomsMatieres.GetValueOrDefault(c.MatiereId, "—"),
                        nomsEnseignants.GetValueOrDefault(c.EnseignantId, "—"),
                        c.Salle))
                    .ToList();
                Jours.Add(new JourEdt(libelle, creneaux));
            }
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurChargement = ex.Message;
        }
        finally
        {
            EstChargement = false;
        }
    }
}
