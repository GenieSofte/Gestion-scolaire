using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views;

public partial class TableauDeBordEnseignantView : UserControl
{
    public TableauDeBordEnseignantView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
