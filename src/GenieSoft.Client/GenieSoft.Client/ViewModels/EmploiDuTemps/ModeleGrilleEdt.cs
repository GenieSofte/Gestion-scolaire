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
/// l'axe du tableau dit déjà l'un des deux.</summary>
public sealed record BlocCreneauEdt(
    Guid Id, double Top, double Hauteur, string Matiere, string SousTitre, string? Salle, int Teinte, string PlageAffichee);

/// <summary>Une colonne de jour (Lundi à Samedi) avec ses créneaux
/// positionnés. La vue place les 6 colonnes par index (Colonnes[0]..
/// Colonnes[5], toujours exactement 6 — voir EmploiDuTempsViewModel.
/// ReprojeterGrille) dans des colonnes de Grid explicites plutôt que via un
/// ItemsControl imbriqué : reste dans la portée du DataContext racine, donc
/// HauteurGrille (VM racine) s'y lie directement sans détour de portée.</summary>
public sealed record JourColonneEdt(string Libelle, IReadOnlyList<BlocCreneauEdt> Blocs);

/// <summary>Une heure de début/fin sélectionnable dans la modale de créneau
/// (pas de TimePicker : aucun écran de ce projet n'en utilise encore un, un
/// choix parmi des créneaux de 30 minutes suffit très largement pour un
/// horaire scolaire et reste au clavier/à la souris sans widget à styliser
/// depuis zéro).</summary>
public sealed record CreneauHoraireOption(TimeSpan Valeur, string Libelle);
