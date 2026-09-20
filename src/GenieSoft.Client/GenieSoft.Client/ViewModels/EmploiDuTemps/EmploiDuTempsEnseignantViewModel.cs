using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.EmploiDuTemps;

/// <summary>Un créneau réel de l'emploi du temps d'un enseignant (voir
/// EmploiDuTempsEnseignantViewModel.JourEdtEnseignant) — plage horaire déjà
/// formatée, classe/matière résolues depuis leurs identifiants (l'enseignant
/// lui-même n'a pas besoin d'être répété, contrairement à CreneauLigne côté
/// classe), salle si renseignée sur le créneau.</summary>
public sealed record CreneauEnseignantLigne(string Plage, string Matiere, string Classe, string? Salle);

/// <summary>Une journée de l'emploi du temps réel d'un enseignant.</summary>
public sealed record JourEdtEnseignant(string Libelle, IReadOnlyList<CreneauEnseignantLigne> Creneaux);

/// <summary>
/// Alimente EmploiDuTempsEnseignantView : l'emploi du temps hebdomadaire réel
/// d'un enseignant. Retravaillée le 2026-09-20 (recommandation UX/UI
/// validée) pour remplacer les données figées de la première transcription
/// par de vraies données — GET /api/creneaux-edt?enseignantId= était déjà
/// supporté côté Api (CreneauxEdtController), seulement jamais appelé côté
/// client avec ce filtre. Même refonte de rendu que l'écran soeur
/// EmploiDuTempsViewModel (classe) : liste de journées à forme variable
/// plutôt qu'un tableau fixe 6×6 supposant un horaire connu à l'avance.
///
/// L'enseignant à afficher vient de ContexteEmploiDuTempsEnseignant.Prochain,
/// posé par EnseignantsListeViewModel/EnseignantsFicheViewModel ("Emploi du
/// temps" du menu "…" ou de la carte latérale).
/// </summary>
public sealed partial class EmploiDuTempsEnseignantViewModel : ViewModelBase
{
    private static readonly string[] LibellesJours = ["Lundi", "Mardi", "Mercredi", "Jeudi", "Vendredi", "Samedi", "Dimanche"];

    private readonly ICreneauEdtRepository _serviceCreneaux;
    private readonly IMatiereRepository _serviceMatieres;
    private readonly IClasseRepository _serviceClasses;
    private readonly (System.Guid EnseignantId, string EnseignantNom)? _enseignant;

    public string NomAffiche { get; }

    /// <summary>Fil d'Ariane (emploi-du-temps-enseignant.html:78-82).</summary>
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

    public ObservableCollection<JourEdtEnseignant> Jours { get; } = [];

    public EmploiDuTempsEnseignantViewModel() : this(new ServiceCreneauxEdt(), new ServiceMatieres(), new ServiceClasses())
    {
    }

    public EmploiDuTempsEnseignantViewModel(ICreneauEdtRepository serviceCreneaux, IMatiereRepository serviceMatieres, IClasseRepository serviceClasses)
    {
        _serviceCreneaux = serviceCreneaux;
        _serviceMatieres = serviceMatieres;
        _serviceClasses = serviceClasses;

        _enseignant = ContexteEmploiDuTempsEnseignant.Prochain;
        ContexteEmploiDuTempsEnseignant.Prochain = null;

        NomAffiche = _enseignant?.EnseignantNom ?? "Zeinabou Moussa";
        FilAriane =
        [
            new("Enseignants", false),
            new("Emploi du temps", true),
        ];

        _ = ChargerAsync();
    }

    private async Task ChargerAsync()
    {
        EstChargement = true;
        ErreurChargement = null;

        if (_enseignant is null)
        {
            ErreurChargement = "Aucun enseignant sélectionné — ouvrez cet écran depuis « Emploi du temps » sur un enseignant.";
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
            var tacheCreneaux = _serviceCreneaux.ObtenirCreneauxAsync(null, _enseignant.Value.EnseignantId, ct);
            var tacheMatieres = _serviceMatieres.ObtenirMatieresAsync(ct);
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            await Task.WhenAll(tacheCreneaux, tacheMatieres, tacheClasses);

            var nomsMatieres = tacheMatieres.Result.ToDictionary(m => m.Id, m => m.Nom);
            var nomsClasses = tacheClasses.Result.ToDictionary(c => c.Id, c => c.Nom);

            Jours.Clear();
            var parJour = tacheCreneaux.Result
                .GroupBy(c => c.JourSemaine)
                .OrderBy(g => g.Key);

            foreach (var groupe in parJour)
            {
                var libelle = groupe.Key is >= 1 and <= 7 ? LibellesJours[groupe.Key - 1] : $"Jour {groupe.Key}";
                var creneaux = groupe
                    .OrderBy(c => c.HeureDebut)
                    .Select(c => new CreneauEnseignantLigne(
                        $"{c.HeureDebut:hh\\hmm} – {c.HeureFin:hh\\hmm}",
                        nomsMatieres.GetValueOrDefault(c.MatiereId, "—"),
                        nomsClasses.GetValueOrDefault(c.ClasseId, "—"),
                        c.Salle))
                    .ToList();
                Jours.Add(new JourEdtEnseignant(libelle, creneaux));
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
