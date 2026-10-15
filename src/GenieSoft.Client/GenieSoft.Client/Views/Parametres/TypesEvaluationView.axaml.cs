using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Parametres;

/// <summary>Section « Types d'évaluation » de Paramètres &gt; Académique (RAPPORT.md §96). Son DataContext est un <c>TypesEvaluationViewModel</c>.</summary>
public partial class TypesEvaluationView : UserControl
{
    public TypesEvaluationView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
