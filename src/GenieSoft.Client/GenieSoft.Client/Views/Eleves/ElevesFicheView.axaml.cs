using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using GenieSoft.Client.Controls;
using GenieSoft.Client.ViewModels.Eleves;

namespace GenieSoft.Client.Views.Eleves;

/// <summary>Code-behind limité à ce que le ViewModel ne peut pas faire : mesurer la largeur (mode compact), relier le fil d'Ariane et copier dans le presse-papiers (RAPPORT.md §106).</summary>
public partial class ElevesFicheView : UserControl
{
    /// <summary>Largeur en dessous de laquelle la fiche se compacte (même seuil que Paramètres).</summary>
    internal const double LargeurCompacteMax = 760;

    private ElevesFicheViewModel? _abonne;

    public ElevesFicheView()
    {
        InitializeComponent();
        SizeChanged += (_, e) => MettreAJourModeCompact(e.NewSize.Width);
        DataContextChanged += (_, _) => AbonnerAuViewModel();

        var filAriane = this.FindControl<Breadcrumb>("filAriane");
        if (filAriane is not null)
        {
            filAriane.MaillonClique += (_, maillon) => (DataContext as ElevesFicheViewModel)?.SurMaillonFilAriane(maillon);
        }
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private void AbonnerAuViewModel()
    {
        if (_abonne is not null)
        {
            _abonne.CopieDemandee -= SurCopieDemandee;
        }

        _abonne = DataContext as ElevesFicheViewModel;
        if (_abonne is not null)
        {
            _abonne.CopieDemandee += SurCopieDemandee;
        }
    }

    private async void SurCopieDemandee(object? expediteur, string texte)
    {
        var viewModel = _abonne;
        if (viewModel is null)
        {
            return;
        }

        try
        {
            var presse = TopLevel.GetTopLevel(this)?.Clipboard;
            if (presse is null)
            {
                viewModel.SignalerResultatCopie(false, texte);
                return;
            }

            // Avalonia 12 : IClipboard n'a plus SetTextAsync(string) ; SetDataAsync(IAsyncDataTransfer) le remplace (même patron que UtilisateursNouveauView).
            using var donnees = new DataTransfer();
            donnees.Add(DataTransferItem.CreateText(texte));
            await presse.SetDataAsync(donnees);
            viewModel.SignalerResultatCopie(true, texte);
        }
        catch (Exception)
        {
            viewModel.SignalerResultatCopie(false, texte);
        }
    }

    private void MettreAJourModeCompact(double largeur)
    {
        if (DataContext is ElevesFicheViewModel viewModel && largeur > 0)
        {
            viewModel.EstCompact = largeur < LargeurCompacteMax;
        }
    }
}
