using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using GenieSoft.Client.Controls;
using GenieSoft.Client.ViewModels.Inscriptions;

namespace GenieSoft.Client.Views.Inscriptions;

public partial class InscriptionsNouveauView : UserControl
{
    public InscriptionsNouveauView()
    {
        InitializeComponent();

        // Même correctif que ElevesNouveauView (RAPPORT.md §39.8/§39.14) :
        // InitializeComponent() ci-dessous (appel direct à
        // AvaloniaXamlLoader.Load, même convention que tous les autres
        // écrans) est la surcharge résolue par le compilateur, pas celle du
        // générateur qui remplirait seul "FilArianeControle" — FindControl
        // le retrouve malgré tout, l'enregistrement NameScope a lieu pendant
        // Load.
        if (this.FindControl<Breadcrumb>("FilArianeControle") is { } filAriane)
        {
            filAriane.MaillonClique += (_, _) =>
            {
                if (DataContext is InscriptionsNouveauViewModel viewModel) viewModel.RetournerVersListe();
            };
        }
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
