using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace GenieSoft.Client.ViewModels.Auth;

/// <summary>Écran affiché à la place du tableau de bord quand
/// ConnexionViewModel.EstAppareilBloque est vrai — jamais de blocage sans message clair
/// (voir docs/superpowers/specs/2026-10-12-licence-appareil-design.md).</summary>
public sealed partial class AppareilBloqueViewModel : ViewModelBase
{
    /// <summary>« Poste non autorisé » seulement si le serveur a refusé ce poste ; sinon « Vérification du poste impossible »
    /// (voir <see cref="MotifBlocageLicence"/>).</summary>
    [ObservableProperty]
    public partial string Titre { get; set; } = MotifBlocageLicence.TitreRefus;

    [ObservableProperty]
    public partial string Message { get; set; } = string.Empty;

    public AppareilBloqueViewModel(string message, string? titre = null)
    {
        Message = message;
        if (titre is not null)
            Titre = titre;
    }

    /// <summary>Levé par « Retour à la connexion » : sans ce bouton, il fallait fermer l'application pour sortir de cet écran (signalé le 2026-10-31).</summary>
    public event EventHandler? RetourConnexionDemande;

    [RelayCommand]
    private void RetourConnexion() => RetourConnexionDemande?.Invoke(this, EventArgs.Empty);
}
