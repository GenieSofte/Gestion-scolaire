using System;

namespace GenieSoft.Client.Services;

/// <summary>Transmet la classe sur laquelle filtrer à la prochaine
/// construction d'ElevesListeViewModel, quand la navigation vient du bouton
/// "Voir les élèves" d'une classe (carte ou fiche) — même patron que
/// ContexteFicheEleve, lu une seule fois par le constructeur puis remis à
/// null immédiatement.</summary>
public static class ContexteFiltreClasseEleves
{
    public static (Guid ClasseId, string ClasseNom)? Prochain { get; set; }
}
