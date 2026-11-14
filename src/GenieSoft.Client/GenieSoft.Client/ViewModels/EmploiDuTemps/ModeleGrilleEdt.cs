using System;
using System.Collections.Generic;

namespace GenieSoft.Client.ViewModels.EmploiDuTemps;

/// <summary>Une classe ou un enseignant sélectionnable dans le sélecteur de
/// sujet de l'écran Emploi du temps (ComboBox) — même projection minimale
/// (Id, Nom déjà résolu) quelle que soit l'entité d'origine.</summary>
public sealed record SujetEdtOption(Guid Id, string Nom);

/// <summary>Un repère horaire de la grille (traits "7h", "8h"…) — Top déjà
/// converti en pixels, alignée sur le même axe que les colonnes de jours.</summary>
public sealed record RepereHeureEdt(double Top, string Libelle);

/// <summary>Un créneau positionné dans la grille (Canvas.Top/Height déjà
/// calculés en pixels à partir de son horaire réel) — voir
/// EmploiDuTempsViewModel.ReprojeterGrille. SousTitre porte l'enseignant en
/// vue "Par classe", ou la classe en vue "Par enseignant" : jamais les deux,
/// l'axe du tableau dit déjà l'un des deux. Accent/Fond/Encre : « #RRGGBB » de
/// PaletteMatieres pour le thème courant. Details : « salle · horaire ».</summary>
public sealed record BlocCreneauEdt(
    Guid Id, double Top, double Hauteur, string Matiere, string SousTitre, string? Salle, string Accent, string Fond, string Encre, string PlageAffichee,
    bool AConflit = false, string? InfoConflit = null)
{
    public string Details => string.IsNullOrWhiteSpace(Salle) ? PlageAffichee : $"{Salle} · {PlageAffichee}";
}

/// <summary>Une destination possible de « Dupliquer ce jour vers… » (Point 8.4 de l'audit) : le jour
/// de la colonne (<see cref="Source"/>, 1 = lundi) et le jour choisi (<see cref="Cible"/>), tous deux
/// portés par l'élément du menu pour que la commande n'ait besoin d'aucun autre contexte.</summary>
public sealed record CibleDuplicationJour(int Source, int Cible, string Libelle);

/// <summary>Une colonne de jour (Lundi à Dimanche, 7 jours — voir
/// EmploiDuTempsViewModel.ReprojeterGrille) avec ses créneaux positionnés.
///
/// Revue d'équipe du 2026-10-05 : la vue affichait jusqu'ici les colonnes
/// par index (Colonnes[0]..Colonnes[5], codé en dur à 6, Dimanche
/// inatteignable) dans des colonnes de Grid dupliquées à la main. Remplacé
/// par un ItemsControl imbriqué sur <see cref="JourColonneEdt"/> lui-même
/// (nombre de colonnes = Colonnes.Count, piloté par les données) — ce qui
/// change la portée du DataContext à l'intérieur de chaque colonne (devient
/// la JourColonneEdt elle-même, plus la ViewModel racine). HauteurGrille
/// est donc désormais dupliquée ici (une copie par colonne, toutes
/// identiques) pour que le Canvas de chaque colonne continue à lier sa
/// hauteur sans remonter jusqu'à la racine.</summary>
public sealed record JourColonneEdt(
    string Libelle, IReadOnlyList<BlocCreneauEdt> Blocs, double HauteurGrille, IReadOnlyList<CibleDuplicationJour> Cibles,
    bool EstAujourdhui = false);

/// <summary>Une heure de début/fin sélectionnable dans la modale de créneau
/// (pas de TimePicker : aucun écran de ce projet n'en utilise encore un, un
/// choix parmi des créneaux de 30 minutes suffit très largement pour un
/// horaire scolaire et reste au clavier/à la souris sans widget à styliser
/// depuis zéro).</summary>
public sealed record CreneauHoraireOption(TimeSpan Valeur, string Libelle);

/// <summary>Une ligne de la légende sous la grille : couleur, matière, enseignant(s) (ou classe(s) en vue
/// « Par enseignant ») et total d'heures par semaine.</summary>
public sealed record LigneLegendeEdt(string Matiere, string Intervenants, double HeuresParSemaine, string Accent)
{
    public string HeuresAffichees => $"{HeuresParSemaine:0.##} h/sem.";
}
