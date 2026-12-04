using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Travail 16 : annuler tout un reçu (toutes ses lignes) avec un motif et le mot de passe retapé. Un reçu ne se modifie
/// jamais : on l'annule, puis on refait le paiement. Reste ouverte sur un échec : le message s'affiche sur place, le mot de passe est vidé.</summary>
public sealed partial class AnnulerRecuViewModel : ModalViewModelBase<string?>
{
    private readonly Func<string, string, CancellationToken, Task<string>> _action;

    public AnnulerRecuViewModel(string numeroRecu, string montant, string nomUtilisateur, Func<string, string, CancellationToken, Task<string>> action)
    {
        _action = action;
        Titre = $"Annuler le reçu {numeroRecu} ?";
        Consigne = $"Les {montant} de ce reçu ne compteront plus : le reste à payer de l'élève est recalculé pour chaque frais. " +
                   "Le reçu reste visible, marqué « ANNULÉ », avec son avis d'annulation. Pour corriger une erreur, refaites ensuite le paiement.";
        Utilisateur = nomUtilisateur;
    }

    public string Titre { get; }

    public string Consigne { get; }

    public string Utilisateur { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ErreurMotif))]
    [NotifyPropertyChangedFor(nameof(PeutConfirmer))]
    public partial string Motif { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeutConfirmer))]
    public partial string MotDePasse { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeutConfirmer))]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    /// <summary>Dit sous le champ, seulement une fois que quelque chose est écrit.</summary>
    public string? ErreurMotif => string.IsNullOrWhiteSpace(Motif) ? null : ServiceRecusLocal.ValiderMotif(Motif);

    public bool PeutConfirmer => !EstEnCours && MotDePasse.Length > 0 && ServiceRecusLocal.ValiderMotif(Motif) is null;

    [RelayCommand]
    private async Task ConfirmerAsync()
    {
        if (!PeutConfirmer) return;
        EstEnCours = true;
        MessageErreur = null;
        try
        {
            var avis = await _action(MotDePasse, Motif, CancellationToken.None);
            MotDePasse = string.Empty;
            Fermer(avis);
        }
        catch (Exception ex) when (ex is DomainException or AppelApiEchoueException)
        {
            MessageErreur = ex.Message;
            MotDePasse = string.Empty;
        }
        catch (Exception)
        {
            MessageErreur = "L'annulation n'a pas abouti. Le reçu reste valable. Réessayez.";
            MotDePasse = string.Empty;
        }
        finally
        {
            EstEnCours = false;
        }
    }

    [RelayCommand]
    private void Annuler()
    {
        if (EstEnCours) return;
        MotDePasse = string.Empty;
        Fermer(null);
    }
}
