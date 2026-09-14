using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Inscriptions;

public partial class InscriptionsNouveauView : UserControl
{
    public InscriptionsNouveauView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
