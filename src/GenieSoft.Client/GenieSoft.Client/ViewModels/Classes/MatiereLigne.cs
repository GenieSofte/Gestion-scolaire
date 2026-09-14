namespace GenieSoft.Client.ViewModels.Classes;

/// <summary>
/// Une ligne du tableau "Matières et enseignants" de la fiche classe
/// (classes-fiche.html:124-143, une par &lt;tr&gt; du tableau .simple-table).
/// Les 9 lignes construites par ClassesFicheViewModel reprennent telles
/// quelles les données de démonstration de la maquette : aucune donnée
/// inventée.
///
/// Simple record positionnel (même choix que NoteLigne/VersementLigne côté
/// Élèves) : rien ici n'est mutable, ce tableau n'a ni case à cocher ni tri.
/// </summary>
public sealed record MatiereLigne(string Matiere, string Enseignant, string Coefficient);
