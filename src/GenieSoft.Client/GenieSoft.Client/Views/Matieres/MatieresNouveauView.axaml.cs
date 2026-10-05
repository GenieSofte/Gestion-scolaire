using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using GenieSoft.Client.Controls;
using GenieSoft.Client.ViewModels.Matieres;

namespace GenieSoft.Client.Views.Matieres;

/// <summary>Code-behind limité au relais d'un évènement d'un contrôle nommé
/// (le fil d'Ariane, 2026-10-05, RAPPORT.md §55) — même séparation que
/// ClassesNouveauView/ElevesNouveauView.</summary>
public partial class MatieresNouveauView : UserControl
{
    public MatieresNouveauView()
    {
        InitializeComponent();

        if (this.FindControl<Breadcrumb>("FilArianeControle") is { } filAriane)
        {
            filAriane.MaillonClique += (_, _) =>
            {
                if (DataContext is MatieresNouveauViewModel viewModel) viewModel.RetournerVersListe();
            };
        }
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
