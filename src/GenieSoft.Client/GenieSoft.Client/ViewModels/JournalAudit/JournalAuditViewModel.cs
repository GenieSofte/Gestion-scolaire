using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Controls;

namespace GenieSoft.Client.ViewModels.JournalAudit;

/// <summary>
/// Alimente JournalAuditView : le contenu de &lt;main class="main-content"&gt;
/// de journal-audit.html (291 lignes, tâche F8 — dernier écran de la Phase
/// F). La sidebar (lignes 16-69) est hors périmètre — portée par AppShell,
/// qui enveloppe cette vue dans MainViewModel, même convention que tous les
/// modules opérationnels précédents.
///
/// Écran STRICTEMENT en lecture seule (UC-016 : le journal d'audit
/// n'accorde que "Consulter", jamais "Exporter", même aux administrateurs) —
/// PREMIER data-table du portage sans case à cocher NI colonne d'actions :
/// pas de sélection, pas de barre groupée, pas de dropdown de ligne,
/// contrairement à UtilisateursListeViewModel/PaiementLigne. Recherche et
/// filtre (3 chips ici, contre 1 pour les listes précédentes) sont VISUELS
/// SEULEMENT, même limite déjà documentée partout ailleurs. Pas de
/// pagination à boutons (journal-audit.html:233-235, un seul pagination-info
/// littéral) : aucune propriété de page n'existe ici.
/// </summary>
public partial class JournalAuditViewModel : ViewModelBase
{
    /// <summary>Fil d'Ariane (journal-audit.html:78-82). "Paramètres" cible
    /// parametres.html dans la maquette, un écran pas encore transcrit :
    /// EstCourant=false suffit ici à poser le style "lien" sans rien
    /// déclencher au clic (navigation réelle différée), même patron que
    /// ElevesNouveauViewModel.FilAriane.</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } =
    [
        new("Paramètres", false),
        new("Journal d'audit", true),
    ];

    /// <summary>Les 9 lignes EXACTES de journal-audit.html:129-217, dans le
    /// même ordre. Aucune donnée inventée.</summary>
    public IReadOnlyList<EntreeJournalLigne> Entrees { get; } =
    [
        new("Aujourd'hui, 08:14", "Halima Garba", "HG", VarianteBadgeAudit.Success, "Paiement enregistré", "Finances", "Ibrahim Moussa · Terminale A · 60 000 FCFA"),
        new("Aujourd'hui, 07:58", "Moussa Illiassou", "MI", VarianteBadgeAudit.Info, "Notes ajoutées", "Notes & bulletins", "Mathématiques · 3ème A"),
        new("Aujourd'hui, 07:42", "Halima Garba", "HG", VarianteBadgeAudit.Neutral, "Connexion", "Utilisateurs", "Tablette Secrétariat — Android"),
        new("Aujourd'hui, 07:42", "Halima Garba", "HG", VarianteBadgeAudit.Neutral, "Synchronisation", "Système", "12 fiches transmises au serveur central"),
        new("Aujourd'hui, 07:30", "Halima Garba", "HG", VarianteBadgeAudit.Info, "Nouvelle inscription", "Élèves", "Rakia Halidou · 3ème A · dossier incomplet"),
        new("Aujourd'hui, 07:28", "Zeinabou Moussa", "ZM", VarianteBadgeAudit.Neutral, "Connexion", "Utilisateurs", "—"),
        new("Aujourd'hui, 07:15", "Amadou Souley", "AS", VarianteBadgeAudit.Neutral, "Connexion", "Utilisateurs", "—"),
        new("Hier, 18:32", "Amadou Souley", "AS", VarianteBadgeAudit.Warn, "Paramètre modifié", "Paramètres", "Délai de justification d'une absence : 3 jours → 5 jours"),
        new("Il y a 6 jours", "Fatima Rabo", "FR", VarianteBadgeAudit.Danger, "Verrouillage de compte", "Sécurité", "5 tentatives échouées"),
    ];

    /// <summary>Champ de recherche de la barre d'outils (journal-audit.html:103,
    /// data-table-search) : lié pour que la saisie fonctionne comme un champ
    /// de texte ordinaire, mais ne filtre aucune ligne.</summary>
    [ObservableProperty]
    public partial string TermeRecherche { get; set; } = string.Empty;

    /// <summary>Trois chips (journal-audit.html:110-112), contre un seul pour
    /// les listes précédentes (ex. UtilisateursListeViewModel.FiltreStatutVisible)
    /// — un booléen de visibilité par chip, retrait purement visuel.</summary>
    [ObservableProperty]
    public partial bool FiltreUtilisateurVisible { get; set; } = true;

    [ObservableProperty]
    public partial bool FiltreTypeActionVisible { get; set; } = true;

    [ObservableProperty]
    public partial bool FiltreDateVisible { get; set; } = true;

    [RelayCommand]
    private void RetirerFiltreUtilisateur() => FiltreUtilisateurVisible = false;

    [RelayCommand]
    private void RetirerFiltreTypeAction() => FiltreTypeActionVisible = false;

    [RelayCommand]
    private void RetirerFiltreDate() => FiltreDateVisible = false;
}
