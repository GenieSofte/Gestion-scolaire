namespace GenieSoft.Client.ViewModels.Examens;

/// <summary>
/// Une ligne de la carte "Candidats" d'un onglet d'examens.html (une par
/// &lt;tr&gt; du tbody data-resultat-scope). Les 4 lignes BEPC (:141-179) et
/// les 2 lignes Baccalauréat (:232-250) reprennent telles quelles les
/// données de démonstration de la maquette : aucune donnée inventée.
///
/// Simple record positionnel (pas d'ObservableObject, contrairement à
/// AppelLigne de Présences/F2) : rien ici n'est mutable. Le
/// <c>resultat-group</c> de chaque ligne (2 boutons "Admis(e)"/"Ajourné(e)")
/// RESSEMBLE au presence-group de F2 mais reste TOUJOURS désactivé — les deux
/// boutons portent <c>disabled</c> dans la maquette elle-même
/// (aria-pressed="false" sur les deux, examens.html:145-146 et suivants), ce
/// n'est donc pas une simplification du portage. Comme aucun état ne varie
/// jamais, ExamensView pose directement 2 Button IsEnabled="False" statiques
/// dans le DataTemplate : pas besoin de propriété Statut/EstAdmis/EstAjourne
/// ici.
/// </summary>
/// <param name="Nom">Nom affiché dans cell-primary-name.</param>
/// <param name="Initiales">Initiales affichées dans l'avatar (cell-primary).</param>
/// <param name="Matricule">Matricule affiché dans cell-primary-sub (ex.
/// "NE-LSA-2026-0104").</param>
/// <param name="Classe">Classe affichée dans la colonne "Classe" (ex. "3ème A",
/// "Terminale A").</param>
public sealed record CandidatExamenLigne(
    string Nom,
    string Initiales,
    string Matricule,
    string Classe);
