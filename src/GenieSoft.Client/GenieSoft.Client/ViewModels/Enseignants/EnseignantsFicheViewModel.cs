using System.Collections.Generic;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Enseignants;

/// <summary>
/// Alimente EnseignantsFicheView : la fiche détail d'un enseignant
/// (enseignants-fiche.html, 348 lignes). L'identité affichée (NomAffiche,
/// InitialesAffichees, StatutAffiche) vient de ContexteFicheEnseignant.Prochain
/// quand la navigation arrive d'EnseignantsListeViewModel (bouton "Ouvrir la
/// fiche complète" du volet de consultation) ; à défaut, elle retombe sur la
/// même enseignante de démonstration qu'avant ce câblage (Zeinabou Moussa) —
/// même patron qu'ElevesFicheViewModel.
///
/// Le reste de la fiche (informations personnelles, contact, classes et
/// matière, historique, emploi du temps, documents) demeure entièrement
/// démonstratif et statique, écrit directement dans EnseignantsFicheView.axaml
/// — aucune donnée réelle derrière (l'Api ne fournit aujourd'hui ni matière,
/// ni classes assignées, ni téléphone pour un enseignant, voir le commentaire
/// de tête d'EnseignantLigne). Aucun onglet, aucune action (Modifier, menu
/// "…", téléchargement de document…) n'est câblé : hors périmètre de cette
/// tâche, comme documenté dans le brief D1.
/// </summary>
public sealed class EnseignantsFicheViewModel : ViewModelBase
{
    public string NomAffiche { get; }
    public string InitialesAffichees { get; }
    public bool ActifAffiche { get; }
    public string StatutAffiche { get; }

    /// <summary>Fil d'Ariane (enseignants-fiche.html:78-82). Le premier
    /// maillon ("Enseignants") navigue vers enseignants.html dans la
    /// maquette ; la vraie navigation entre écrans est hors périmètre de
    /// cette phase, donc EstCourant=false suffit à lui donner le style
    /// "lien" sans jamais rien déclencher au clic — même patron
    /// qu'ElevesFicheViewModel.FilAriane.</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; }

    public EnseignantsFicheViewModel()
    {
        var contexte = ContexteFicheEnseignant.Prochain;
        ContexteFicheEnseignant.Prochain = null;

        NomAffiche = contexte?.Nom ?? "Zeinabou Moussa";
        InitialesAffichees = contexte?.Initiales ?? "ZM";
        ActifAffiche = contexte?.Actif ?? true;
        StatutAffiche = contexte?.StatutLibelle ?? "Actif";

        FilAriane =
        [
            new("Enseignants", false),
            new(NomAffiche, true),
        ];
    }
}
