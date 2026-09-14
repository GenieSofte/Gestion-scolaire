using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>
/// Alimente DocumentsView : le contenu de &lt;main class="main-content"&gt; de
/// documents.html (lignes 76-239). La sidebar (lignes 16-69) est hors
/// périmètre — portée par AppShell, qui enveloppe cette vue dans
/// MainViewModel, même convention que MatieresListeViewModel/FinancesViewModel.
///
/// documents.css (3 lignes, brief G1) le dit explicitement : cet écran
/// réutilise TEL QUEL le moteur de liste d'Élèves (recherche, tri, sélection)
/// — donc les mêmes limites s'appliquent ici. Recherche, filtre et tri de
/// colonne sont VISUELS SEULEMENT (app.js, hors périmètre de la
/// transcription Avalonia). Comme MatieresListeViewModel (et contrairement à
/// Finances/Élèves), documents.html n'a PAS de pagination à boutons
/// (:226-228, un seul pagination-info, pas de pagination-controls) : aucune
/// propriété de page n'existe ici, le texte de DocumentsView est statique.
/// Le seul comportement réellement câblé de bout en bout reste la sélection
/// multiple -> barre de sélection groupée (documents.html:230-236).
/// </summary>
public partial class DocumentsViewModel : ViewModelBase
{
    public ObservableCollection<DocumentLigne> Lignes { get; } = ConstruireLignes();

    /// <summary>Champ de recherche de la barre d'outils (documents.html:89,
    /// data-table-search) : lié pour que la saisie fonctionne comme un champ
    /// de texte ordinaire, mais ne filtre aucune ligne.</summary>
    [ObservableProperty]
    public partial string TermeRecherche { get; set; } = string.Empty;

    /// <summary>Chip UNIQUE "Type : Reçu" (documents.html:97). Son retrait
    /// est purement visuel : aucune ligne de démonstration ne porte de type
    /// à refiltrer réellement, même simplification que
    /// FinancesViewModel.FiltreStatutVisible/MatieresListeViewModel.FiltreCycleVisible.</summary>
    [ObservableProperty]
    public partial bool FiltreTypeVisible { get; set; } = true;

    /// <summary>Nombre de lignes actuellement cochées. Recalculé par
    /// <see cref="RecalculerSelection"/> à chaque changement de
    /// <see cref="DocumentLigne.EstSelectionne"/> sur n'importe quelle
    /// ligne.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BarreSelectionVisible))]
    [NotifyPropertyChangedFor(nameof(TexteSelection))]
    public partial int NombreSelectionnes { get; set; }

    /// <summary>Visibilité de la barre de sélection groupée (documents.html:230,
    /// data-bulk-bar hidden au départ) : apparaît dès qu'au moins une ligne
    /// est cochée.</summary>
    public bool BarreSelectionVisible => NombreSelectionnes > 0;

    /// <summary>Texte de la barre (documents.html:231, bulk-bar-count).</summary>
    public string TexteSelection => $"{NombreSelectionnes} document(s) sélectionné(s)";

    /// <summary>Case "tout sélectionner" de l'en-tête (documents.html:104,
    /// data-select-all). Même simplification que les autres listes déjà
    /// transcrites (pas d'état indéterminé).</summary>
    public bool ToutSelectionne
    {
        get => Lignes.Count > 0 && Lignes.All(l => l.EstSelectionne);
        set
        {
            foreach (var ligne in Lignes) ligne.EstSelectionne = value;
        }
    }

    public DocumentsViewModel()
    {
        foreach (var ligne in Lignes)
        {
            ligne.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(DocumentLigne.EstSelectionne)) RecalculerSelection();
            };
        }
    }

    private void RecalculerSelection()
    {
        NombreSelectionnes = Lignes.Count(l => l.EstSelectionne);
        OnPropertyChanged(nameof(ToutSelectionne));
    }

    [RelayCommand]
    private void RetirerFiltreType() => FiltreTypeVisible = false;

    /// <summary>documents.html:234, data-bulk-clear : décoche toutes les
    /// lignes, ce qui referme la barre par le même chemin que n'importe quel
    /// décochage individuel (RecalculerSelection, via l'abonnement du
    /// constructeur).</summary>
    [RelayCommand]
    private void AnnulerSelection()
    {
        foreach (var ligne in Lignes) ligne.EstSelectionne = false;
    }

    /// <summary>Les 7 lignes de démonstration de documents.html:114-210, dans
    /// le même ordre. Aucune donnée inventée.</summary>
    private static ObservableCollection<DocumentLigne> ConstruireLignes() =>
    [
        new("Bulletin T1 2026–2027", "BU", TypeDocument.Bulletin, "Aminata Souleymane · 3ème A", "5 sept. 2026"),
        new("Reçu N° REC-2026-000118", "RE", TypeDocument.Recu, "Aminata Souleymane · 3ème A", "2 sept. 2026"),
        new("Carte scolaire 2026–2027", "CA", TypeDocument.CarteScolaire, "Aminata Souleymane · 3ème A", "1 sept. 2026"),
        new("Reçu N° REC-2026-000117", "RE", TypeDocument.Recu, "Hadiza Rabo · 6ème A", "28 août 2026"),
        new("Carte scolaire 2026–2027", "CA", TypeDocument.CarteScolaire, "Rakia Halidou · 3ème A", "20 août 2026"),
        new("Reçu N° REC-2026-000095", "RE", TypeDocument.Recu, "Oumarou Sani · 6ème A", "15 août 2026"),
        new("Certificat de scolarité", "CE", TypeDocument.Certificat, "Boubacar Tondi · 5ème B", "5 août 2026"),
    ];
}
