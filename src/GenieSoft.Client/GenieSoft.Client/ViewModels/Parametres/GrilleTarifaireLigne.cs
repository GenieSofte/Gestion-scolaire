using System.Collections.Generic;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>
/// Une grille tarifaire (parametres.html:294-342, un &lt;li class="device-row"&gt;
/// de #tariff-list, onglet « Frais de scolarité », Phase H3). Record simple
/// (comme <see cref="TypeEvaluationLigne"/>) plutôt qu'ObservableObject
/// (comme <see cref="TrimestreLigne"/>) : rien n'y change après construction,
/// aucune commande d'ajout/édition/retrait réelle n'existe sur cet écran
/// (le menu "..." de chaque ligne et le bouton "Nouvelle grille tarifaire"
/// sont tous deux INERTES, décision H1 déjà actée — modale #modal-tariff
/// hors périmètre de ce lot).
///
/// <see cref="Secteur"/> est délibérément séparé de
/// <see cref="TypesEnseignement"/> (plutôt qu'une seule liste homogène de
/// libellés, l'autre option offerte par le brief H3) : les deux ne partagent
/// PAS la même variante visuelle de badge (secteur = fond SageTintBrush/texte
/// Sage700Brush posés directement sur l'instance côté vue, type
/// d'enseignement = variante "neutral" déjà existante du ControlTheme Badge
/// partagé) — modéliser un badge "secteur" comme un champ singulier à part,
/// plutôt qu'un indicateur de variante par entrée d'une liste unique, rend
/// cette distinction explicite dans les données elles-mêmes et évite tout
/// converter bool→variante côté XAML pour un cas qui ne compte jamais plus
/// d'un badge secteur par ligne (:299/316/332, toujours exactement un).
/// </summary>
/// <param name="Nom">Titre en gras de la ligne (:297/314/330, style
/// "font-weight:var(--weight-semibold)" inline dans le HTML source).</param>
/// <param name="Secteur">Libellé du badge secteur — "Public" ou "Privé"
/// (:299/316/332), TOUJOURS exactement un par ligne.</param>
/// <param name="TypesEnseignement">Libellés des badges "type d'enseignement"
/// (:300-301/317/333) — "Général" et/ou "Professionnel", un ou deux selon la
/// ligne, rendus dans l'ordre de cette liste avec la variante "neutral" déjà
/// existante (Resources/Controls/Badge.axaml).</param>
/// <param name="SousTexte">Montant/tranches affiché sous les badges
/// (:303/319/335).</param>
public sealed record GrilleTarifaireLigne(string Nom, string Secteur, IReadOnlyList<string> TypesEnseignement, string SousTexte);
