using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;

namespace GenieSoft.Client.ViewModels.Notes;

/// <summary>
/// Alimente NotesView : le contenu de &lt;main class="main-content"&gt; de
/// notes.html (lignes 76-357), à 2 onglets — "Saisie des notes" (:90-296) et
/// "Bulletins" (:298-354). Un seul ViewModel pour les deux, même convention
/// qu'ElevesFicheViewModel/PresencesViewModel (Phase F2). La sidebar (lignes
/// 16-69) est hors périmètre — portée par AppShell, qui enveloppe cette vue
/// dans MainViewModel.
///
/// Onglet "Saisie des notes" : la vraie différence de fond avec Présences
/// (Phase F2) — le ComboBox Classe/Matière/Période sont liés pour un
/// comportement de champ ordinaire (rien d'autre n'en dépend), mais la
/// moyenne pondérée de chaque NoteEleveLigne ET le résumé de classe
/// (grade-summary) sont RÉELLEMENT recalculés à chaque note saisie —
/// reproduisant recalcRow/recalcSummary (notes.html:449-473), PAS un texte
/// littéral comme le grade-summary de Présences. Le modal "Nouvelle
/// évaluation" (colonne dynamique) est hors périmètre : les coefficients
/// 1/1/2 sont donc FIXES ici, jamais lus depuis l'en-tête.
///
/// Onglet "Bulletins" : Banner + 3 StatCard + tableau "Génération par
/// classe" (ItemsControl, 11 lignes fixes, PAS de ListBox — collection trop
/// petite pour le verrou D2, même raisonnement que ClassesListeView). Aucun
/// bouton n'est câblé (génération réelle hors périmètre).
/// </summary>
public partial class NotesViewModel : ViewModelBase
{
    // ---------- Onglet "Saisie des notes" ----------

    /// <summary>ComboBox "Classe" (notes.html:95-101, 11 options, mêmes
    /// libellés que ClassesListeView/Présences) — "3ème A" (:99) sélectionnée,
    /// 7e option donc index 6.</summary>
    [ObservableProperty]
    public partial int ClasseIndex { get; set; } = 6;

    /// <summary>ComboBox "Matière" (notes.html:108-118, 10 options, mêmes
    /// libellés que MatieresListeView) — "Mathématiques" (:109) sélectionnée,
    /// 1ère option donc index 0.</summary>
    [ObservableProperty]
    public partial int MatiereIndex { get; set; }

    /// <summary>ComboBox "Période" (notes.html:127-129) — "Trimestre 1"
    /// sélectionnée, index 0.</summary>
    [ObservableProperty]
    public partial int PeriodeIndex { get; set; }

    public ObservableCollection<NoteEleveLigne> LignesNotes { get; } = ConstruireLignesNotes();

    /// <summary>"Moyenne affichée X / 20" (notes.html:287, gs-moyenne) —
    /// RECALCULÉ (recalcSummary, :466-473), moyenne des Moyenne non-nulles
    /// des 10 lignes. .toFixed(1) SANS retirer le ".0" final (:470),
    /// contrairement à Max/Min ci-dessous.</summary>
    [ObservableProperty]
    public partial string MoyenneAffichee { get; set; } = string.Empty;

    /// <summary>"Note la plus haute Y / 20" (:288, gs-max) — max des Moyenne
    /// non-nulles, ".0" final retiré (:471, replace(/\.0$/, '')) : "17 / 20",
    /// pas "17,0 / 20".</summary>
    [ObservableProperty]
    public partial string NoteMaxAffichee { get; set; } = string.Empty;

    /// <summary>"Note la plus basse Z / 20" (:289, gs-min) — min des Moyenne
    /// non-nulles, même règle de troncature que Max.</summary>
    [ObservableProperty]
    public partial string NoteMinAffichee { get; set; } = string.Empty;

    // ---------- Onglet "Bulletins" ----------

    public ObservableCollection<ClasseBulletinLigne> LignesBulletins { get; } = ConstruireLignesBulletins();

    public NotesViewModel()
    {
        foreach (var ligne in LignesNotes)
        {
            // Même patron que PresencesViewModel s'abonnant à
            // AbsenceLigne.PropertyChanged : MoyenneValeur change dès qu'une
            // des 3 notes change (NotifyPropertyChangedFor sur NoteEleveLigne),
            // ce qui suffit à déclencher le recalcul du résumé de classe.
            ligne.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(NoteEleveLigne.MoyenneValeur)) RecalculerResume();
            };
        }

        RecalculerResume();
    }

    /// <summary>Reproduit recalcSummary (notes.html:466-473) sur les moyennes
    /// non-nulles des 10 lignes de démonstration.</summary>
    private void RecalculerResume()
    {
        var moyennes = LignesNotes
            .Select(l => l.MoyenneValeur)
            .Where(m => m is not null)
            .Select(m => m!.Value)
            .ToList();

        if (moyennes.Count == 0)
        {
            MoyenneAffichee = "— / 20";
            NoteMaxAffichee = "— / 20";
            NoteMinAffichee = "— / 20";
            return;
        }

        MoyenneAffichee = $"{FormaterUneDecimale(moyennes.Average())} / 20";
        NoteMaxAffichee = $"{FormaterSansZeroFinal(moyennes.Max())} / 20";
        NoteMinAffichee = $"{FormaterSansZeroFinal(moyennes.Min())} / 20";
    }

    /// <summary>.toFixed(1).replace('.', ',') (notes.html:470) — toujours 1
    /// décimale, jamais retirée.</summary>
    private static string FormaterUneDecimale(decimal valeur) =>
        valeur.ToString("F1", CultureInfo.InvariantCulture).Replace('.', ',');

    /// <summary>.toFixed(1).replace(/\.0$/, '').replace('.', ',')
    /// (notes.html:471-472) — 1 décimale sauf si elle est nulle, auquel cas
    /// elle est retirée ("17", pas "17,0" ; "12,5" reste tel quel).</summary>
    private static string FormaterSansZeroFinal(decimal valeur) =>
        (valeur % 1 == 0
            ? valeur.ToString("F0", CultureInfo.InvariantCulture)
            : valeur.ToString("F1", CultureInfo.InvariantCulture))
        .Replace('.', ',');

    /// <summary>Les 10 lignes de démonstration de notes.html:158-276 (sur les
    /// 40 réelles d'une classe, voir pagination-info :271-273), dans le même
    /// ordre. Aucune donnée inventée.</summary>
    private static ObservableCollection<NoteEleveLigne> ConstruireLignesNotes() =>
    [
        new("Moussa Abdou", "MA", "NE-LSA-2026-0130", 11m, 12m, 12.5m),
        new("Rahinatou Boubacar", "RB", "NE-LSA-2026-0119", 15m, 16m, 16.5m),
        new("Ali Boureima", "AB", "NE-LSA-2026-0121", 9m, 7m, 8m),
        new("Rakia Halidou", "RH", "NE-LSA-2026-0104", 8m, 9m, 9.5m),
        new("Yacouba Hamidou", "YH", "NE-LSA-2026-0112", 10m, 11m, 11.5m),
        new("Zeinabou Hassane", "ZH", "NE-LSA-2026-0125", 14m, 15m, 15.5m),
        new("Ramatou Issa", "RI", "NE-LSA-2026-0134", 16m, 17m, 17.5m),
        new("Idi Karimou", "IK", "NE-LSA-2026-0138", 9m, 10m, 10.5m),
        new("Fati Oumarou", "FO", "NE-LSA-2026-0142", 12m, 13m, 13.5m),
        new("Aminata Souleymane", "AS", "NE-LSA-2026-0107", 13m, 14m, 14.5m),
    ];

    /// <summary>Les 11 lignes de notes.html:339-349, dans le même ordre.
    /// Aucune donnée inventée.</summary>
    private static ObservableCollection<ClasseBulletinLigne> ConstruireLignesBulletins() =>
    [
        new("6ème A", 52, "—", false, "Générer"),
        new("6ème B", 49, "—", false, "Générer"),
        new("5ème A", 47, "—", false, "Générer"),
        new("5ème B", 44, "—", false, "Générer"),
        new("4ème A", 41, "—", false, "Générer"),
        new("4ème B", 38, "—", false, "Générer"),
        new("3ème A", 40, "12,4", true, "Continuer"),
        new("3ème B", 36, "—", false, "Générer"),
        new("2nde A", 35, "—", false, "Générer"),
        new("1ère A", 29, "—", false, "Générer"),
        new("Terminale A", 26, "—", false, "Générer"),
    ];
}
