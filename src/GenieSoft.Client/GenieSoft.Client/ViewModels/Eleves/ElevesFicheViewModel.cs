using System.Collections.Generic;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Eleves;

/// <summary>
/// Alimente ElevesFicheView : la fiche détail d'un élève (eleves-fiche.html,
/// 482 lignes). L'identité affichée (NomAffiche, MatriculeAffiche,
/// ActifAffiche) vient de ContexteFicheEleve.Prochain quand la navigation
/// arrive d'ElevesListeViewModel (Task 6) ; à défaut, elle retombe sur la
/// même élève de démonstration que la 6e ligne d'ElevesListeViewModel
/// (Aminata Souleymane, NE-LSA-2026-0107, 3ème A).
///
/// Comme ElevesListeViewModel, l'essentiel de cette fiche est démonstratif
/// et statique : la tâche C3 documente explicitement que la plupart des
/// sections (informations personnelles, contacts, historique, documents,
/// situation financière) n'ont besoin d'AUCUNE liaison dynamique — leur
/// contenu est écrit directement dans ElevesFicheView.axaml, comme les 15
/// lignes d'ElevesListeViewModel le sont pour la liste. Seules deux listes
/// (Notes, Versements) passent par une propriété ici : leurs lignes
/// alimentent un ItemsControl (le brief C3 le demande explicitement pour le
/// gabarit ".simple-table"), ce qui suppose une collection à lier plutôt que
/// des lignes répétées à la main dans le XAML.
///
/// Aucun onglet, aucune action (Modifier, menu "…", Ajouter un tuteur,
/// télécharger un document…) n'est câblé : tous hors périmètre de cette
/// tâche, comme documenté dans le brief.
/// </summary>
public sealed class ElevesFicheViewModel : ViewModelBase
{
    public string NomAffiche { get; }
    public string MatriculeAffiche { get; }
    public bool ActifAffiche { get; }

    /// <summary>Texte du badge de statut (eleves-fiche.html:90, ligne 70 de
    /// ElevesFicheView.axaml). Corrige un défaut relevé en revue : le badge
    /// changeait déjà de couleur via ActifAffiche/Classes.danger mais son
    /// Content restait le littéral "Actif", ce qui affichait le mot "Actif"
    /// en rouge pour une élève inactive. Reprend EleveLigne.StatutLibelle
    /// (même calcul, même convention de repli que NomAffiche/MatriculeAffiche/
    /// ActifAffiche) au lieu de dupliquer la logique ici.</summary>
    public string StatutAffiche { get; }

    /// <summary>Fil d'Ariane (eleves-fiche.html:78-82). Le premier maillon
    /// ("Élèves") navigue vers eleves.html dans la maquette ; la vraie
    /// navigation entre écrans est hors périmètre de cette phase (différée
    /// en fin de feuille de route), donc EstCourant=false suffit à lui
    /// donner le style "lien" sans jamais rien déclencher au clic — voir
    /// Controls/Breadcrumb.cs, qui ne construit lui-même aucune navigation.</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; }

    public ElevesFicheViewModel()
    {
        var contexte = ContexteFicheEleve.Prochain;
        ContexteFicheEleve.Prochain = null;

        NomAffiche = contexte?.Nom ?? "Aminata Souleymane";
        MatriculeAffiche = contexte?.Matricule ?? "NE-LSA-2026-0107";
        ActifAffiche = contexte?.Actif ?? true;
        StatutAffiche = contexte?.StatutLibelle ?? "Actif";

        FilAriane =
        [
            new("Élèves", false),
            new(NomAffiche, true),
        ];
    }

    /// <summary>Les 9 lignes de démonstration du relevé de notes
    /// (eleves-fiche.html:232-240), dans le même ordre. Aucune donnée
    /// inventée.</summary>
    public IReadOnlyList<NoteLigne> Notes { get; } =
    [
        new("Mathématiques", "4", "14", "Bon trimestre"),
        new("Français", "4", "13", "Ensemble satisfaisant"),
        new("Sciences (SVT)", "2", "15", "Très bon niveau"),
        new("Physique-Chimie", "3", "12", "Peut mieux faire"),
        new("Histoire-Géographie", "2", "11", "Manque de régularité"),
        new("Informatique", "1", "16", "Excellent travail"),
        new("Anglais", "2", "14", "Bonne participation"),
        new("Éducation physique et sportive", "1", "15", "Très bon esprit"),
        new("Éducation islamique", "1", "17", "Excellents résultats"),
    ];

    /// <summary>Les 3 lignes de démonstration de l'échéancier
    /// (eleves-fiche.html:292-306), dans le même ordre. Aucune donnée
    /// inventée — voir VersementLigne pour le détail des propriétés qui
    /// distinguent les 3 formes que prend la cellule Statut.</summary>
    public IReadOnlyList<VersementLigne> Versements { get; } =
    [
        new("Versement 1 sur 3", "60 000 FCFA", "Réglé le 20 août 2026", AvecRecu: false, AVenir: false, Echeance: null),
        new("Versement 2 sur 3", "60 000 FCFA", "Réglé le 2 sept. 2026", AvecRecu: true, AVenir: false, Echeance: null),
        new("Versement 3 sur 3", "60 000 FCFA", "", AvecRecu: false, AVenir: true, Echeance: "échéance 15 déc. 2026"),
    ];
}
