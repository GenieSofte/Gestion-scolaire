using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;

namespace GenieSoft.Client.Views.Parametres;

/// <summary>Une case de tarif (RAPPORT.md §100, Phase 1) : le montant, ou « — » ; un clic ouvre la saisie en ligne, Entrée enregistre, Échap annule.
/// Elle ne dépend que de son DataContext (<see cref="ViewModels.Parametres.CelluleTarif"/>) : la même vue sert à la matrice et aux cartes de l'écran étroit.
/// <see cref="Compact"/> ajoute le nom du type de frais au-dessus du montant (dans une carte, la colonne qui le portait n'existe plus).</summary>
public partial class CelluleTarifView : UserControl
{
    public static readonly StyledProperty<bool> CompactProperty = AvaloniaProperty.Register<CelluleTarifView, bool>(nameof(Compact));

    public CelluleTarifView()
    {
        InitializeComponent();

        // À l'ouverture de la saisie, le champ prend le focus avec son contenu sélectionné : on tape le nouveau montant sans autre geste.
        var champ = this.FindControl<TextBox>("ChampMontant")!;
        champ.PropertyChanged += (_, e) =>
        {
            if (e.Property == IsVisibleProperty && champ.IsVisible)
            {
                Dispatcher.UIThread.Post(() =>
                {
                    champ.Focus();
                    champ.SelectAll();
                });
            }
        };
    }

    public bool Compact
    {
        get => GetValue(CompactProperty);
        set => SetValue(CompactProperty, value);
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
