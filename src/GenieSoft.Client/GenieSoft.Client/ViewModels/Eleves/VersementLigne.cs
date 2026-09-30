using System;

namespace GenieSoft.Client.ViewModels.Eleves;

/// <summary>
/// Une ligne de l'échéancier de l'onglet "Finances" (eleves-fiche.html:
/// 292-306, une par &lt;tr&gt; du tableau .simple-table). Construite depuis
/// les vrais échéanciers/paiements de l'élève depuis le 2026-09-30 (bug
/// signalé par l'utilisateur : "Voir le reçu" restait affiché même sans
/// aucun paiement réel — les 3 lignes étaient une pure démonstration
/// codée en dur) — voir ElevesFicheViewModel.ConstruireVersements.
///
/// La cellule "Statut" est hétérogène d'une ligne à l'autre (texte simple,
/// texte + lien "Voir le reçu", ou badge + échéance) — d'où les propriétés
/// séparées ci-dessous plutôt qu'une seule chaîne : le DataTemplate de la
/// colonne Statut (ElevesFicheView.axaml) bascule leur visibilité au lieu
/// d'interpréter une chaîne, même idiome que les trois booléens de badge
/// d'EleveLigne (EstAJour/EstEnRetard/EstImpaye).</summary>
/// <param name="StatutTexte">Texte simple de règlement ("Réglé le ...") ;
/// vide pour une ligne "À venir", dont la cellule montre un badge à la
/// place.</param>
/// <param name="AVenir">Affiche le badge neutre "À venir" et
/// <see cref="Echeance"/> à la place de StatutTexte — échéancier dont le
/// solde n'est pas encore soldé.</param>
/// <param name="RecuId">Identifiant du reçu du dernier paiement de cet
/// échéancier, ou null si aucun paiement n'a encore de reçu associé —
/// pilote <see cref="AvecRecu"/> ET la navigation réelle de "Voir le reçu"
/// (ElevesFicheViewModel.VoirRecuCommand), même patron que
/// PaiementLigne.DernierRecuId/FinancesViewModel.VoirRecuCommand.</param>
public sealed record VersementLigne(
    string Versement,
    string Montant,
    string StatutTexte,
    bool AVenir,
    string? Echeance,
    Guid? RecuId)
{
    public bool AvecRecu => RecuId is not null;
}
