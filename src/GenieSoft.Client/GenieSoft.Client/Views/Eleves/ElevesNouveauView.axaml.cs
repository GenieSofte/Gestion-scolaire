using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Eleves;

public partial class ElevesNouveauView : UserControl
{
    public ElevesNouveauView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
