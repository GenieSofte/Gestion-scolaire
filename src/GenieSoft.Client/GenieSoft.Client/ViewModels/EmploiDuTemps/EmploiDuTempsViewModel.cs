using System.Collections.Generic;
using GenieSoft.Client.Controls;

namespace GenieSoft.Client.ViewModels.EmploiDuTemps;

/// <summary>
/// Alimente EmploiDuTempsView : l'emploi du temps hebdomadaire de 3ème A
/// (emploi-du-temps.html, tâche F1, 1er écran de la Phase F). Comme
/// ElevesFicheViewModel, tout le contenu est démonstratif et statique : les
/// 5 paires de l'en-tête (doc-info-grid) et les 12 cellules du tableau
/// horaire sont écrites directement dans EmploiDuTempsView.axaml — le brief
/// F1 demande explicitement un Grid fixe (pas un ItemsControl) pour ce
/// tableau, il n'y a donc aucune collection à exposer ici pour lui. Seul le
/// fil d'Ariane suit le patron déjà établi par ElevesFicheViewModel/
/// ClassesFicheViewModel (une propriété liée par Breadcrumb.Items).
/// </summary>
public sealed class EmploiDuTempsViewModel : ViewModelBase
{
    /// <summary>Fil d'Ariane (emploi-du-temps.html:78-82). Le premier maillon
    /// ("Classes") navigue vers classes.html dans la maquette ; la vraie
    /// navigation entre écrans est hors périmètre de cette phase, donc
    /// EstCourant=false suffit à lui donner le style "lien" sans jamais rien
    /// déclencher au clic — voir Controls/Breadcrumb.cs.</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } =
    [
        new("Classes", false),
        new("Emploi du temps", true),
    ];
}
