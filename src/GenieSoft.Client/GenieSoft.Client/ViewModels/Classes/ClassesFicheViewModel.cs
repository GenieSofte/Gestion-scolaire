using System.Collections.Generic;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Classes;

/// <summary>
/// Alimente ClassesFicheView : la fiche détail d'une classe
/// (classes-fiche.html, 328 lignes). L'identité affichée (NomAffiche,
/// TypeAffiche) vient de ContexteFicheClasse.Prochain quand la navigation
/// arrive de ClassesListeViewModel (bouton "Ouvrir la fiche complète" du
/// volet de consultation) ; à défaut, elle retombe sur la même classe de
/// démonstration qu'avant ce câblage ("3ème A", Général) — même patron
/// qu'ElevesFicheViewModel/EnseignantsFicheViewModel.
///
/// EffectifAffiche (2026-09-20) reflète lui aussi l'identité réelle, calculé
/// par ClassesListeViewModel (comptage d'Inscriptions) et transmis avec le
/// reste via ContexteFicheClasse — voir le commentaire de tête de
/// ClasseCarte. Le reste de la fiche (salle, présence, emploi du temps,
/// alertes) demeure entièrement démonstratif et statique, écrit directement
/// dans ClassesFicheView.axaml — la salle n'est stockée nulle part (même
/// commentaire de tête). Seules deux listes
/// (Matières, Élèves) passent par une propriété ici, pour alimenter un
/// ItemsControl (patron ".simple-table", identique à celui d'ElevesFicheView).
///
/// Différence de fond avec les deux fiches précédentes (brief D2) : PAS
/// d'onglets — classes-fiche.html enchaîne .fiche-header puis directement
/// .fiche-columns, sans .tabs. Aucun TabControl n'est construit par
/// ClassesFicheView.axaml.
///
/// Aucune action (Modifier, menu "…", "Faire l'appel", "Voir tous les
/// élèves"…) n'est câblée : toutes hors périmètre de cette tâche, comme
/// documenté dans le brief D2.
/// </summary>
public sealed class ClassesFicheViewModel : ViewModelBase
{
    public string NomAffiche { get; }
    public string TypeAffiche { get; }
    public string EffectifAffiche { get; }

    /// <summary>Fil d'Ariane (classes-fiche.html:78-82). Le premier maillon
    /// ("Classes") navigue vers classes.html dans la maquette ; la vraie
    /// navigation entre écrans est hors périmètre de cette phase, donc
    /// EstCourant=false suffit à lui donner le style "lien" sans jamais rien
    /// déclencher au clic — même patron qu'ElevesFicheViewModel.FilAriane.</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; }

    public ClassesFicheViewModel()
    {
        var contexte = ContexteFicheClasse.Prochain;
        ContexteFicheClasse.Prochain = null;

        NomAffiche = contexte?.Nom ?? "3ème A";
        TypeAffiche = contexte?.TypeEnseignementLibelle ?? "Général";
        EffectifAffiche = contexte?.TexteEffectif ?? "40 / 45 élèves";

        FilAriane =
        [
            new("Classes", false),
            new(NomAffiche, true),
        ];
    }

    /// <summary>Les 9 lignes de démonstration de "Matières et enseignants"
    /// (classes-fiche.html:133-141), dans le même ordre. Aucune donnée
    /// inventée.</summary>
    public IReadOnlyList<MatiereLigne> Matieres { get; } =
    [
        new("Mathématiques", "Moussa Illiassou", "4"),
        new("Français", "Zeinabou Moussa", "4"),
        new("Physique-Chimie", "Adamou Chaibou", "3"),
        new("Sciences (SVT)", "Aïssa Boubacar", "2"),
        new("Histoire-Géographie", "Ibrahim Garba", "2"),
        new("Anglais", "Ramatou Adamou", "2"),
        new("Informatique", "Yacouba Boureima", "1"),
        new("Éducation physique et sportive", "Boureima Hamidou", "1"),
        new("Éducation islamique", "Fatima Rabo", "1"),
    ];

    /// <summary>Les 10 lignes de démonstration de "Élèves de la classe"
    /// (classes-fiche.html:161-170), sur les 40 élèves réels de la classe —
    /// voir le texte "10 sur 40 élèves affichés." posé sous le tableau dans
    /// ClassesFicheView.axaml. Aucune donnée inventée.</summary>
    public IReadOnlyList<EleveClasseLigne> Eleves { get; } =
    [
        new("Aminata Souleymane", "NE-LSA-2026-0107"),
        new("Rakia Halidou", "NE-LSA-2026-0104"),
        new("Yacouba Hamidou", "NE-LSA-2026-0112"),
        new("Rahinatou Boubacar", "NE-LSA-2026-0119"),
        new("Ali Boureima", "NE-LSA-2026-0121"),
        new("Zeinabou Hassane", "NE-LSA-2026-0125"),
        new("Moussa Abdou", "NE-LSA-2026-0130"),
        new("Ramatou Issa", "NE-LSA-2026-0134"),
        new("Idi Karimou", "NE-LSA-2026-0138"),
        new("Fati Oumarou", "NE-LSA-2026-0142"),
    ];
}
