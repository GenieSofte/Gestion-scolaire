namespace GenieSoft.Client.ViewModels.JournalAudit;

/// <summary>Variante visuelle du badge "Action" (journal-audit.html:134/144/
/// 154/164/174/184/194/204/214, badge--success/info/neutral/warn/danger) —
/// les 5 variantes que Badge.cs prend déjà en charge sont TOUTES utilisées
/// sur cet écran, une par ligne au minimum. Nommée d'après la classe CSS
/// elle-même (pas un statut métier comme StatutPaiement/Finances) : rien ici
/// ne varie selon une règle de domaine, seule la maquette dicte quelle
/// variante porte chaque ligne.</summary>
public enum VarianteBadgeAudit
{
    Success,
    Info,
    Neutral,
    Warn,
    Danger,
}

/// <summary>
/// Une ligne du tableau Journal d'audit (journal-audit.html:129-217, une par
/// &lt;tr&gt;). Les 9 lignes construites par JournalAuditViewModel reprennent
/// telles quelles les données de démonstration de la maquette : aucune
/// donnée inventée.
///
/// Simple record positionnel (pas d'ObservableObject) : rien ici n'est
/// mutable, même idiome que CandidatExamenLigne (Examens/F4) — ce tableau
/// est STRICTEMENT en lecture seule (UC-016), aucune ligne ne porte de case
/// à cocher ni d'état sélectionnable, contrairement à PaiementLigne/
/// UtilisateurLigne.
///
/// Cinq booléens calculés (Est*) plutôt qu'une chaîne de classe de style,
/// même idiome que PaiementLigne.EstAJour/EstEnRetard/EstImpaye : Classes.
/// success/info/neutral/warn/danger sont posées d'avance dans le
/// DataTemplate de JournalAuditView, seule leur bascule est liée à
/// <see cref="Variante"/>.
/// </summary>
/// <param name="Horodatage">Colonne "Horodatage" (:130 etc., class="text-muted"),
/// déjà formatée telle que la maquette l'affiche (ex. "Aujourd'hui, 08:14",
/// "Il y a 6 jours") — pas de DateTime réel ici, la maquette ne pose que du
/// texte relatif figé.</param>
/// <param name="Nom">Nom affiché dans cell-primary-name (:132 etc.).</param>
/// <param name="Initiales">Initiales affichées dans l'avatar sm (:132 etc.).</param>
/// <param name="Variante">Variante du badge "Action" (:134 etc.).</param>
/// <param name="Action">Libellé du badge "Action" (:134 etc., ex. "Paiement
/// enregistré").</param>
/// <param name="Module">Colonne "Module" (:135 etc., PAS text-muted,
/// contrairement à Horodatage/Détail).</param>
/// <param name="Detail">Colonne "Détail" (:136 etc., class="text-muted").</param>
public sealed record EntreeJournalLigne(
    string Horodatage,
    string Nom,
    string Initiales,
    VarianteBadgeAudit Variante,
    string Action,
    string Module,
    string Detail)
{
    public bool EstSuccess => Variante == VarianteBadgeAudit.Success;
    public bool EstInfo => Variante == VarianteBadgeAudit.Info;
    public bool EstNeutral => Variante == VarianteBadgeAudit.Neutral;
    public bool EstWarn => Variante == VarianteBadgeAudit.Warn;
    public bool EstDanger => Variante == VarianteBadgeAudit.Danger;
}
