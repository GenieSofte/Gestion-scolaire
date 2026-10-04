using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using GenieSoft.Client.Controls;
using GenieSoft.Client.ViewModels.Classes;

namespace GenieSoft.Client.Views.Classes;

/// <summary>Code-behind limité au relais d'un évènement d'un contrôle nommé
/// (le fil d'Ariane, 2026-10-04, RAPPORT.md §44) — même séparation
/// qu'EnseignantsNouveauView/ElevesNouveauView.</summary>
public partial class ClassesNouveauView : UserControl
{
    public ClassesNouveauView()
    {
        InitializeComponent();

        if (this.FindControl<Breadcrumb>("FilArianeControle") is { } filAriane)
        {
            filAriane.MaillonClique += (_, _) =>
            {
                if (DataContext is ClassesNouveauViewModel viewModel) viewModel.RetournerVersListe();
            };
        }
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
