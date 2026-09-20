using System.Collections.Generic;

namespace GenieSoft.Client.ViewModels.EmploiDuTemps;

/// <summary>Un créneau réel affiché dans une journée de l'emploi du temps
/// (voir EmploiDuTempsViewModel.JourEdt) — plage horaire déjà formatée,
/// matière/enseignant résolus depuis leurs identifiants, salle si
/// renseignée sur le créneau (CreneauEdt.Salle, distincte de la salle
/// habituelle de la classe).</summary>
public sealed record CreneauLigne(string Plage, string Matiere, string Enseignant, string? Salle);

/// <summary>Une journée de l'emploi du temps réel d'une classe, avec ses
/// créneaux triés par heure de début.</summary>
public sealed record JourEdt(string Libelle, IReadOnlyList<CreneauLigne> Creneaux);
