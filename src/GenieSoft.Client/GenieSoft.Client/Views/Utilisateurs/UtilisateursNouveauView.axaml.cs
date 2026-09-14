using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Utilisateurs;

public partial class UtilisateursNouveauView : UserControl
{
    public UtilisateursNouveauView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
