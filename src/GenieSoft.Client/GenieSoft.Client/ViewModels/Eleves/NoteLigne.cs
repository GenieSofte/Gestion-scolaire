namespace GenieSoft.Client.ViewModels.Eleves;

/// <summary>
/// Une ligne du relevé de notes de l'onglet "Notes" (eleves-fiche.html:
/// 232-240, une par &lt;tr&gt; du tableau .simple-table). Les 9 lignes
/// construites par ElevesFicheViewModel reprennent telles quelles les
/// données de démonstration de la maquette : aucune donnée inventée.
///
/// Un simple record positionnel (pas d'ObservableObject, contrairement à
/// EleveLigne) : rien ici n'est mutable — ce tableau n'a ni case à cocher ni
/// tri, juste des données affichées telles quelles.
/// </summary>
public sealed record NoteLigne(string Matiere, string Coefficient, string Note, string Appreciation);
