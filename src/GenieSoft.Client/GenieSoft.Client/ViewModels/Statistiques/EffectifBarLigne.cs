namespace GenieSoft.Client.ViewModels.Statistiques;

/// <summary>Une ligne de liste à barres de StatistiquesView : libellé, barre, valeur, part en pourcentage.</summary>
/// <param name="Libelle">Texte à gauche (« 6ème A », « 11–13 ans », « Admis »).</param>
/// <param name="Pourcentage">Largeur de la barre, de 0 à 100 (PourcentageEnColonneProgression).</param>
/// <param name="Valeur">Effectif brut, déjà formaté (« 34 »).</param>
/// <param name="Ton">Couleur de la barre : « sauge », « info », « succes », « danger », « attente », « neutre » (styles de StatistiquesView).</param>
/// <param name="Part">Part de l'ensemble, déjà formatée (« 42 % ») ; vide quand elle n'a pas de sens.</param>
public sealed record EffectifBarLigne(string Libelle, double Pourcentage, string Valeur, string Ton = "sauge", string Part = "");
