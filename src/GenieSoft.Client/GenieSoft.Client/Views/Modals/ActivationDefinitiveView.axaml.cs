using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using GenieSoft.Client.ViewModels.Modals;

namespace GenieSoft.Client.Views.Modals;

/// <summary>Assistant de décisions définitives (RAPPORT.md §93). Le seul code propre à la vue : placer le curseur
/// dans le champ du mot de passe à l'arrivée sur l'étape de confirmation, pour que l'on puisse taper tout de suite.</summary>
public partial class ActivationDefinitiveView : UserControl
{
    private ActivationDefinitiveViewModel? _viewModel;

    public ActivationDefinitiveView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Rattacher();
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private void Rattacher()
    {
        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged -= SurChangementViewModel;
        }

        _viewModel = DataContext as ActivationDefinitiveViewModel;

        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged += SurChangementViewModel;
        }
    }

    private void SurChangementViewModel(object? expediteur, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ActivationDefinitiveViewModel.Etape) && _viewModel?.EstEtapeConfirmation == true)
        {
            Dispatcher.UIThread.Post(() => this.FindControl<TextBox>("ChampMotDePasse")?.Focus());
        }
    }
}
