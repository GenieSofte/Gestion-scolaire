using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using GenieSoft.Client.Controls;
using GenieSoft.Client.ViewModels.Enseignants;

namespace GenieSoft.Client.Views.Enseignants;

/// <summary>Code-behind limité au relais d'un évènement d'un contrôle nommé
/// (le fil d'Ariane) — même séparation qu'ElevesNouveauView.</summary>
public partial class EnseignantsNouveauView : UserControl
{
    public EnseignantsNouveauView()
    {
        InitializeComponent();

        if (this.FindControl<Breadcrumb>("FilArianeControle") is { } filAriane)
        {
            filAriane.MaillonClique += (_, _) =>
            {
                if (DataContext is EnseignantsNouveauViewModel viewModel) viewModel.RetournerVersListe();
            };
        }
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
