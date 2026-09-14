using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace GenieSoft.Client.ViewModels.Notes;

/// <summary>
/// Une ligne du tableau de saisie (notes.html:158-276, une par &lt;tr&gt; de
/// #grades-table). Les 10 instances construites par NotesViewModel reprennent
/// telles quelles les 10 premières lignes de démonstration de la maquette
/// (sur les 40 réelles d'une classe, voir pagination-info :271-273) : aucune
/// donnée inventée.
///
/// Contrairement à AppelLigne (Phase F2), la donnée qui varie ici n'est pas
/// un simple état trois-boutons mais 3 notes chiffrées réellement modifiables
/// (NumericUpDown, voir NotesView.axaml) dont dépend une moyenne PONDÉRÉE
/// réellement recalculée — la vraie différence de fond avec Présences,
/// documentée dans le brief F3.
///
/// decimal? plutôt que double? (que suggérait littéralement le brief) : même
/// type que NumericUpDown.Value côté Avalonia (Avalonia.Controls.NumericUpDown,
/// StyledProperty&lt;decimal?&gt;) — déjà le choix fait par
/// ClassesNouveauViewModel.EffectifMaximum pour son propre NumericUpDown
/// (Views/Classes/ClassesNouveauView.axaml:143), qui documente explicitement
/// vouloir éviter toute conversion implicite entre TwoWay Binding et le
/// contrôle. Un double? fonctionnerait sans doute aussi (Avalonia sait
/// convertir entre types numériques dans son moteur de binding), mais
/// decimal? reste le choix déjà établi dans ce projet pour ce contrôle précis.
/// </summary>
public partial class NoteEleveLigne : ObservableObject
{
    /// <summary>Nom affiché dans cell-primary-name.</summary>
    public string Nom { get; }

    /// <summary>Initiales affichées dans l'avatar (cell-primary).</summary>
    public string Initiales { get; }

    /// <summary>Matricule affiché dans cell-primary-sub (préfixe
    /// "NE-LSA-2026-" commun, comme Présences).</summary>
    public string Matricule { get; }

    /// <summary>"Devoir 1 /20", coefficient 1 (notes.html:150/164).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MoyenneValeur))]
    [NotifyPropertyChangedFor(nameof(Moyenne))]
    public partial decimal? NoteDevoir1 { get; set; }

    /// <summary>"Devoir 2 /20", coefficient 1 (notes.html:151/165).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MoyenneValeur))]
    [NotifyPropertyChangedFor(nameof(Moyenne))]
    public partial decimal? NoteDevoir2 { get; set; }

    /// <summary>"Composition /20", coefficient 2 (notes.html:152/166).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MoyenneValeur))]
    [NotifyPropertyChangedFor(nameof(Moyenne))]
    public partial decimal? NoteComposition { get; set; }

    /// <summary>
    /// Moyenne pondérée brute, ou null si aucune des 3 notes n'est renseignée
    /// — reproduit exactement recalcRow (notes.html:449-464) : coefficients
    /// FIXES 1/1/2 (PAS lus depuis l'en-tête, puisqu'aucune colonne
    /// dynamique n'existe dans ce portage — le modal "Nouvelle évaluation"
    /// est hors périmètre), chaque note vide EXCLUE de la moyenne (pas
    /// traitée comme 0) et donc son poids retranché du dénominateur, plutôt
    /// qu'un simple null-check global.
    /// </summary>
    public decimal? MoyenneValeur
    {
        get
        {
            decimal somme = 0;
            int poids = 0;

            if (NoteDevoir1 is { } d1) { somme += d1 * 1; poids += 1; }
            if (NoteDevoir2 is { } d2) { somme += d2 * 1; poids += 1; }
            if (NoteComposition is { } comp) { somme += comp * 2; poids += 2; }

            return poids > 0 ? somme / poids : null;
        }
    }

    /// <summary>Texte de la cellule "Moyenne /20" (notes.html:167,
    /// &lt;strong&gt;12,0&lt;/strong&gt;) : "—" si les 3 notes sont vides,
    /// sinon 1 décimale et virgule française — .toFixed(1).replace('.', ',')
    /// du JS source (:462), reproduit ici par ToString("F1") suivi d'un
    /// Replace('.', ',') explicite plutôt qu'une CultureInfo française
    /// globale (même idiome que les autres écrans : aucune vraie
    /// localisation n'existe encore dans ce projet, seule la virgule
    /// décimale est reproduite au cas par cas).</summary>
    public string Moyenne => MoyenneValeur is { } m
        ? m.ToString("F1", CultureInfo.InvariantCulture).Replace('.', ',')
        : "—";

    public NoteEleveLigne(string nom, string initiales, string matricule, decimal? noteDevoir1, decimal? noteDevoir2, decimal? noteComposition)
    {
        Nom = nom;
        Initiales = initiales;
        Matricule = matricule;
        NoteDevoir1 = noteDevoir1;
        NoteDevoir2 = noteDevoir2;
        NoteComposition = noteComposition;
    }
}
