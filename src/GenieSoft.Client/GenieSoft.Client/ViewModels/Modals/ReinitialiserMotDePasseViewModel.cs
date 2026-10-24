using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>« Réinitialiser le mot de passe » d'un autre compte : l'administrateur confirme avec SON mot de passe, revérifié par le serveur.
/// Une session restée ouverte sur un poste ne suffit donc plus à prendre la main sur les comptes de l'établissement. Rend le mot de passe
/// temporaire généré (null si l'administrateur renonce) ; un mot de passe faux laisse la modale ouverte, l'erreur sous le champ.</summary>
public sealed partial class ReinitialiserMotDePasseViewModel : ModalViewModelBase<string?>
{
    private readonly Guid _utilisateurId;
    private readonly IUtilisateurRepository _serviceUtilisateurs;

    public string Recapitulatif { get; }

    [ObservableProperty]
    public partial string MotDePasseAdministrateur { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool MotDePasseVisible { get; set; }

    [ObservableProperty]
    public partial string? ErreurMotDePasse { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConfirmerCommand))]
    public partial bool EstEnCours { get; set; }

    public ReinitialiserMotDePasseViewModel(Guid utilisateurId, string nomAffiche, IUtilisateurRepository serviceUtilisateurs)
    {
        _utilisateurId = utilisateurId;
        _serviceUtilisateurs = serviceUtilisateurs;
        Recapitulatif = $"{nomAffiche} recevra un mot de passe temporaire, valable 72 heures, à remplacer dès sa connexion. "
            + "Son mot de passe actuel cessera de fonctionner et ses sessions ouvertes seront fermées.";
    }

    partial void OnMotDePasseAdministrateurChanged(string value) => ErreurMotDePasse = null;

    [RelayCommand]
    private void BasculerVisibiliteMotDePasse() => MotDePasseVisible = !MotDePasseVisible;

    [RelayCommand(CanExecute = nameof(PeutConfirmer))]
    private async Task ConfirmerAsync()
    {
        MessageErreur = null;
        if (string.IsNullOrWhiteSpace(MotDePasseAdministrateur))
        {
            ErreurMotDePasse = "Saisissez votre mot de passe pour confirmer.";
            return;
        }

        EstEnCours = true;
        try
        {
            var motDePasseTemporaire = await _serviceUtilisateurs.ReinitialiserMotDePasseAsync(_utilisateurId, MotDePasseAdministrateur, CancellationToken.None);
            MotDePasseAdministrateur = string.Empty;
            Fermer(motDePasseTemporaire);
        }
        catch (AppelApiEchoueException ex) when (ex.CodeHttp == 400)
        {
            // Refus du serveur avec un message destiné à l'utilisateur (mot de passe faux) : sous le champ, saisie effacée.
            MotDePasseAdministrateur = string.Empty;
            ErreurMotDePasse = ex.Message;
        }
        catch (Exception ex) when (ex is AppelApiEchoueException or DomainException)
        {
            MessageErreur = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            MessageErreur = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCours = false;
        }
    }

    private bool PeutConfirmer => !EstEnCours;

    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnCours)
        {
            MotDePasseAdministrateur = string.Empty;
            Fermer(null);
        }
    }
}
