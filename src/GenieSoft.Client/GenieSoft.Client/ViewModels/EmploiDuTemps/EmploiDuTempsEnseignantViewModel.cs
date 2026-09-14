using System.Collections.Generic;
using GenieSoft.Client.Controls;

namespace GenieSoft.Client.ViewModels.EmploiDuTemps;

/// <summary>
/// Alimente EmploiDuTempsEnseignantView : l'emploi du temps hebdomadaire de
/// Zeinabou Moussa (emploi-du-temps-enseignant.html, tâche F1, 2e écran de
/// la Phase F). Même raisonnement que EmploiDuTempsViewModel (écran soeur,
/// même tâche) : tout le contenu — 5 paires d'info-grid, 25 cellules du
/// tableau horaire dont 8 seulement non vides — est écrit directement dans
/// EmploiDuTempsEnseignantView.axaml, aucune collection à exposer ici. Seul
/// le fil d'Ariane suit le patron déjà établi.
/// </summary>
public sealed class EmploiDuTempsEnseignantViewModel : ViewModelBase
{
    /// <summary>Fil d'Ariane (emploi-du-temps-enseignant.html:78-82). Le
    /// premier maillon ("Enseignants") navigue vers enseignants.html dans la
    /// maquette ; la vraie navigation entre écrans est hors périmètre de
    /// cette phase, donc EstCourant=false suffit à lui donner le style
    /// "lien" sans jamais rien déclencher au clic.</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } =
    [
        new("Enseignants", false),
        new("Emploi du temps", true),
    ];
}
