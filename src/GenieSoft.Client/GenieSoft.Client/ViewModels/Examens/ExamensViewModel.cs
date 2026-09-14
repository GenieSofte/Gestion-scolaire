using System.Collections.Generic;

namespace GenieSoft.Client.ViewModels.Examens;

/// <summary>
/// Alimente ExamensView : le contenu de &lt;main class="main-content"&gt; de
/// examens.html (362 lignes, tâche F4 — dernier écran de la Phase F). La
/// sidebar (lignes 16-69) est hors périmètre — portée par AppShell, qui
/// enveloppe cette vue dans MainViewModel, même convention que tous les
/// modules opérationnels précédents (Présences F2, Notes F3…).
///
/// Écran BEAUCOUP plus petit que F1/F2/F3 : 2 onglets (BEPC/Baccalauréat) à
/// structure identique, chacun avec une carte de session (titre, sous-titre,
/// stepper à 4 étapes TOUJOURS dans le même état, 2 actions dont une
/// TOUJOURS désactivée) et une carte "Candidats" à effectif minuscule (4 ou
/// 2 lignes détaillées sur les 76/26 réels de chaque session). Contrairement
/// à AppelLigne (Présences/F2), AUCUNE ligne ni action de cet écran n'est
/// interactive : le stepper ne progresse jamais, "Marquer les candidats
/// convoqués" reste désactivé, et le resultat-group de chaque candidat porte
/// deux boutons disabled dans la maquette elle-même (examens.html:145-146).
/// Seules les 2 collections de candidats varient donc entre les deux onglets
/// — tout le reste (titres, sous-titres, stepper, notes) est posé en
/// littéral directement dans ExamensView.axaml, même idiome que le
/// grade-summary littéral de PresencesView.
/// </summary>
public sealed class ExamensViewModel
{
    /// <summary>Carte "Candidats" de l'onglet BEPC (examens.html:135-179), 4
    /// lignes EXACTES sur les 76 candidats éligibles réels (76 = 3ème A
    /// (40) + 3ème B (36), voir le sous-titre littéral de la carte de
    /// session dans la vue).</summary>
    public IReadOnlyList<CandidatExamenLigne> CandidatsBepc { get; } =
    [
        new("Rakia Halidou", "RH", "NE-LSA-2026-0104", "3ème A"),
        new("Aminata Souleymane", "AS", "NE-LSA-2026-0107", "3ème A"),
        new("Yacouba Hamidou", "YH", "NE-LSA-2026-0112", "3ème A"),
        new("Rahinatou Boubacar", "RB", "NE-LSA-2026-0119", "3ème A"),
    ];

    /// <summary>Carte "Candidats" de l'onglet Baccalauréat (examens.html:
    /// 232-250), 2 lignes EXACTES sur les 26 candidats éligibles réels
    /// (Terminale A).</summary>
    public IReadOnlyList<CandidatExamenLigne> CandidatsBac { get; } =
    [
        new("Fatima Ousmane", "FO", "NE-LSA-2026-0266", "Terminale A"),
        new("Ibrahim Moussa", "IM", "NE-LSA-2026-0271", "Terminale A"),
    ];
}
