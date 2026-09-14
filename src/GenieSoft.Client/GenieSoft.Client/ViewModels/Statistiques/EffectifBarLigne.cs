namespace GenieSoft.Client.ViewModels.Statistiques;

/// <summary>
/// Une ligne de liste à barres (statistiques.html, une par &lt;li
/// class="stat-bar-row"&gt; : :211-215 pour "Effectif par âge", :223-236
/// pour "Effectif par classe"). Réutilisée telle quelle pour les DEUX listes
/// de StatistiquesView (âge, classe) : même forme de données dans les deux
/// cas — libellé à gauche, barre de progression au centre, valeur numérique
/// à droite (statistiques.css:17, .stat-bar-row).
///
/// Simple record positionnel (même choix que MatiereLigne/ClasseCarte) :
/// rien ici n'est mutable, ces listes n'ont ni case à cocher ni tri.
/// </summary>
/// <param name="Libelle">Texte affiché à gauche (stat-bar-label, ex. "11-12 ans"
/// ou "6ème A").</param>
/// <param name="Pourcentage">Largeur du remplissage de .progress-fill
/// (style="width:…%" dans le HTML), un littéral par ligne — consommé par
/// PourcentageEnColonneProgression (Converters/ProgressionConverters.cs),
/// même converter et même patron que ClassesListeView (brief D2).</param>
/// <param name="Valeur">Texte affiché à droite (stat-bar-value), déjà
/// formaté (effectif brut, ex. "210").</param>
public sealed record EffectifBarLigne(string Libelle, double Pourcentage, string Valeur);
