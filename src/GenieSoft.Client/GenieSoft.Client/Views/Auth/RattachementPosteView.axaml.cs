using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Auth;

public partial class RattachementPosteView : UserControl
{
    /// <summary>En dessous de cette largeur, le panneau de marque disparaît : le formulaire prend toute la place (petit écran, tablette).</summary>
    public const double LargeurMinPanneauMarque = 760;

    public RattachementPosteView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        var etroit = e.NewSize.Width < LargeurMinPanneauMarque;
        var ecrin = this.FindControl<Grid>("Ecrin");
        var panneau = this.FindControl<Border>("PanneauMarque");
        if (ecrin is null || panneau is null) return;

        panneau.IsVisible = !etroit;
        ecrin.ColumnDefinitions[0].Width = etroit ? new GridLength(0) : new GridLength(5, GridUnitType.Star);
    }
}
