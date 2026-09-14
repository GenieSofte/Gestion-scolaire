namespace GenieSoft.Client.ViewModels.Eleves;

/// <summary>
/// Une ligne de l'échéancier de l'onglet "Finances" (eleves-fiche.html:
/// 292-306, une par &lt;tr&gt; du tableau .simple-table). Les 3 lignes
/// construites par ElevesFicheViewModel reprennent telles quelles les
/// données de démonstration de la maquette.
///
/// La cellule "Statut" est hétérogène d'une ligne à l'autre (texte simple,
/// texte + lien "Voir le reçu", ou badge + échéance) — d'où les propriétés
/// séparées ci-dessous plutôt qu'une seule chaîne : le DataTemplate de la
/// colonne Statut (ElevesFicheView.axaml) bascule leur visibilité au lieu
/// d'interpréter une chaîne, même idiome que les trois booléens de badge
/// d'EleveLigne (EstAJour/EstEnRetard/EstImpaye).</summary>
/// <param name="StatutTexte">Texte simple de règlement (lignes 1 et 2,
/// eleves-fiche.html:295/300) ; vide pour la ligne "À venir" (ligne 3), dont
/// la cellule montre un badge à la place.</param>
/// <param name="AvecRecu">Ligne 2 seulement (eleves-fiche.html:300) : ajoute
/// le séparateur "·" et le lien "Voir le reçu" après StatutTexte.</param>
/// <param name="AVenir">Ligne 3 seulement (eleves-fiche.html:305) : affiche
/// le badge neutre "À venir" et <see cref="Echeance"/> à la place de
/// StatutTexte.</param>
public sealed record VersementLigne(
    string Versement,
    string Montant,
    string StatutTexte,
    bool AvecRecu,
    bool AVenir,
    string? Echeance);
