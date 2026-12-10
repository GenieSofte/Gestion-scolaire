using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Auth;

/// <summary>AUDIT S-2 : écran posé par-dessus la session après une période d'inactivité. Le travail en cours reste derrière, intact. Les
/// essais comptent sur le compte (<see cref="IServiceReverificationMotDePasse"/>) : relancer l'application n'en redonne pas.</summary>
public sealed partial class VerrouillageViewModel : ViewModelBase
{
    private readonly IServiceReverificationMotDePasse _reverification;

    public VerrouillageViewModel(IServiceReverificationMotDePasse reverification, string nomComplet)
    {
        _reverification = reverification;
        NomComplet = nomComplet;
    }

    public string NomComplet { get; }

    [ObservableProperty]
    public partial string MotDePasse { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? Erreur { get; set; }

    /// <summary>Œil du champ : masqué à chaque verrouillage (nouvel écran), après chaque essai et au bout de <see cref="DelaiMasquage"/>,
    /// pour qu'un mot de passe ne reste jamais affiché sur un poste laissé seul.</summary>
    [ObservableProperty]
    public partial bool MotDePasseVisible { get; set; }

    public TimeSpan DelaiMasquage { get; init; } = TimeSpan.FromSeconds(10);

    private CancellationTokenSource? _masquage;

    [RelayCommand]
    private void BasculerVisibiliteMotDePasse()
    {
        _masquage?.Cancel();
        MotDePasseVisible = !MotDePasseVisible;
        if (!MotDePasseVisible) return;
        var jeton = (_masquage = new CancellationTokenSource()).Token;
        _ = Task.Delay(DelaiMasquage, jeton).ContinueWith(_ => MotDePasseVisible = false, jeton, TaskContinuationOptions.OnlyOnRanToCompletion, SynchronizationContext.Current is null ? TaskScheduler.Default : TaskScheduler.FromCurrentSynchronizationContext());
    }

    public event EventHandler? Deverrouille;

    public event EventHandler? DeconnexionDemandee;

    [RelayCommand]
    private async Task DeverrouillerAsync()
    {
        var resultat = await _reverification.VerifierAsync(MotDePasse, CancellationToken.None);
        MotDePasse = string.Empty;
        _masquage?.Cancel();
        MotDePasseVisible = false;

        if (resultat.Statut == StatutReverification.Valide)
        {
            Erreur = null;
            Deverrouille?.Invoke(this, EventArgs.Empty);
            return;
        }

        Erreur = resultat.Statut switch
        {
            StatutReverification.MotDePasseIncorrect => resultat.EssaisRestants == 1
                ? "Mot de passe incorrect. Il reste 1 essai."
                : $"Mot de passe incorrect. Il reste {resultat.EssaisRestants} essais.",
            StatutReverification.CompteVerrouille => resultat.VerrouilleJusquA is { } fin
                ? $"Trop d'essais : compte bloqué jusqu'à {fin.ToLocalTime():HH:mm}. Vous pouvez aussi vous déconnecter."
                : "Trop d'essais : compte bloqué. Vous pouvez aussi vous déconnecter.",
            _ => "Vérification impossible sur ce poste. Veuillez vous déconnecter, puis vous reconnecter.",
        };
    }

    [RelayCommand]
    private void SeDeconnecter() => DeconnexionDemandee?.Invoke(this, EventArgs.Empty);
}
