using Avalonia;
using Avalonia.Controls;

namespace GenieSoft.Client.Views.Auth;

public partial class VerrouillageView : UserControl
{
    public VerrouillageView()
    {
        InitializeComponent();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ChampMotDePasse.Focus();
    }
}
