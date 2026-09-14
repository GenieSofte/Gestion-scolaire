using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace GenieSoft.Client.ViewModels.Finances;

/// <summary>
/// Alimente FinancesView : le contenu de &lt;main class="main-content"&gt; de
/// finances.html (lignes 76-343). La sidebar est hors périmètre — portée par
/// AppShell, qui enveloppe cette vue dans MainViewModel.
///
/// finances.css (3 lignes) le dit explicitement : cet écran réutilise TEL
/// QUEL le moteur de liste d'Élèves (recherche, tri, sélection, pagination)
/// et les cartes de stats du tableau de bord — donc les mêmes limites
/// s'appliquent ici. Recherche, filtre, tri de colonne et pagination sont
/// VISUELS SEULEMENT (app.js, hors périmètre de la transcription Avalonia).
/// Le seul comportement réellement câblé de bout en bout est la sélection
/// multiple -> barre de sélection groupée (§"bulk-bar", finances.html:334-341),
/// exactement comme ElevesListeViewModel.
/// </summary>
public partial class FinancesViewModel : ViewModelBase
{
    public ObservableCollection<PaiementLigne> Lignes { get; } = ConstruireLignes();

    /// <summary>Champ de recherche de la barre d'outils (finances.html:110,
    /// data-table-search) : lié pour que la saisie fonctionne comme un champ
    /// de texte ordinaire, mais ne filtre aucune ligne (voir le commentaire
    /// de tête).</summary>
    [ObservableProperty]
    public partial string TermeRecherche { get; set; } = string.Empty;

    /// <summary>Chip UNIQUE "Statut : En retard" (finances.html:118). Son
    /// retrait est purement visuel : aucune ligne de démonstration ne porte
    /// de statut à refiltrer réellement.</summary>
    [ObservableProperty]
    public partial bool FiltreStatutVisible { get; set; } = true;

    /// <summary>Nombre de lignes actuellement cochées. Recalculé par
    /// <see cref="RecalculerSelection"/> à chaque changement de
    /// <see cref="PaiementLigne.EstSelectionne"/> sur n'importe quelle
    /// ligne.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BarreSelectionVisible))]
    [NotifyPropertyChangedFor(nameof(TexteSelection))]
    public partial int NombreSelectionnes { get; set; }

    /// <summary>Visibilité de la barre de sélection groupée (finances.html:334,
    /// data-bulk-bar hidden au départ) : apparaît dès qu'au moins une ligne
    /// est cochée.</summary>
    public bool BarreSelectionVisible => NombreSelectionnes > 0;

    /// <summary>Texte de la barre (finances.html:335, bulk-bar-count).</summary>
    public string TexteSelection => $"{NombreSelectionnes} élève(s) sélectionné(s)";

    /// <summary>Case "tout sélectionner" de l'en-tête (finances.html:125,
    /// data-select-all). Même simplification assumée qu'ElevesListeViewModel
    /// (pas d'état indéterminé).</summary>
    public bool ToutSelectionne
    {
        get => Lignes.Count > 0 && Lignes.All(l => l.EstSelectionne);
        set
        {
            foreach (var ligne in Lignes) ligne.EstSelectionne = value;
        }
    }

    public FinancesViewModel()
    {
        foreach (var ligne in Lignes)
        {
            ligne.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(PaiementLigne.EstSelectionne)) RecalculerSelection();
            };
        }
    }

    private void RecalculerSelection()
    {
        NombreSelectionnes = Lignes.Count(l => l.EstSelectionne);
        OnPropertyChanged(nameof(ToutSelectionne));
    }

    [RelayCommand]
    private void RetirerFiltreStatut() => FiltreStatutVisible = false;

    /// <summary>finances.html:339, data-bulk-clear : décoche toutes les
    /// lignes, ce qui referme la barre par le même chemin que n'importe quel
    /// décochage individuel (RecalculerSelection, via l'abonnement du
    /// constructeur).</summary>
    [RelayCommand]
    private void AnnulerSelection()
    {
        foreach (var ligne in Lignes) ligne.EstSelectionne = false;
    }

    /// <summary>Les 10 lignes de démonstration de finances.html:137-305, dans
    /// le même ordre. Aucune donnée inventée.</summary>
    private static ObservableCollection<PaiementLigne> ConstruireLignes() =>
    [
        new("Hadiza Rabo", "HR", "NE-LSA-2026-0031", "6ème A", "60 000 / 60 000 FCFA", 60000, "0 FCFA", "Réglée", StatutPaiement.AJour),
        new("Oumarou Sani", "OS", "NE-LSA-2026-0032", "6ème A", "30 000 / 60 000 FCFA", 30000, "30 000 FCFA", "20 août 2026", StatutPaiement.EnRetard),
        new("Aïchatou Ali", "AA", "NE-LSA-2026-0058", "5ème B", "60 000 / 60 000 FCFA", 60000, "0 FCFA", "Réglée", StatutPaiement.AJour),
        new("Rakia Halidou", "RH", "NE-LSA-2026-0104", "3ème A", "0 / 60 000 FCFA", 0, "60 000 FCFA", "20 août 2026", StatutPaiement.Impaye),
        new("Aminata Souleymane", "AS", "NE-LSA-2026-0107", "3ème A", "60 000 / 60 000 FCFA", 60000, "0 FCFA", "Réglée", StatutPaiement.AJour),
        new("Abdoul Karim Moussa", "AM", "NE-LSA-2026-0140", "4ème B", "0 / 60 000 FCFA", 0, "60 000 FCFA", "20 août 2026", StatutPaiement.Impaye),
        new("Harouna Adamou", "HA", "NE-LSA-2026-0203", "2nde A", "20 000 / 60 000 FCFA", 20000, "40 000 FCFA", "20 août 2026", StatutPaiement.EnRetard),
        new("Mahamadou Issa", "MI", "NE-LSA-2026-0240", "1ère A", "0 / 60 000 FCFA", 0, "60 000 FCFA", "20 août 2026", StatutPaiement.Impaye),
        new("Fatima Ousmane", "FO", "NE-LSA-2026-0266", "Terminale A", "60 000 / 60 000 FCFA", 60000, "0 FCFA", "Réglée", StatutPaiement.AJour),
        new("Ibrahim Moussa", "IM", "NE-LSA-2026-0271", "Terminale A", "60 000 / 60 000 FCFA", 60000, "0 FCFA", "Réglée", StatutPaiement.AJour),
    ];
}
