using System;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using GenieSoft.Client.ViewModels.Modals;

namespace GenieSoft.Client.Views.Modals;

public partial class GuideUtilisationView : UserControl
{
    private GuideUtilisationViewModel? _abonne;

    public GuideUtilisationView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    /// <summary>Un nouveau chapitre s'ouvre à son début, pas à la hauteur où l'on lisait le précédent.</summary>
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_abonne is not null) _abonne.PropertyChanged -= SurChangement;
        _abonne = DataContext as GuideUtilisationViewModel;
        if (_abonne is not null) _abonne.PropertyChanged += SurChangement;
    }

    private void SurChangement(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(GuideUtilisationViewModel.ChapitreSelectionne) && this.FindControl<ScrollViewer>("DefilementChapitre") is { } defilement)
            defilement.Offset = new Vector(0, 0);
    }
}
