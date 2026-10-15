using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>Bloc « Mot de passe » de l'onglet Compte et sécurité (RAPPORT.md §102, lot 1A). Remplace trois champs dont les erreurs sortaient de l'écran :
/// formulaire vertical, critères cochés en direct sous le nouveau mot de passe (<see cref="ReglesMotDePasse"/>, la même règle que le service local, la première connexion et
/// l'amorçage), confirmation par une modale qui dit ce que l'utilisateur ne voit pas — l'ancien mot de passe cesse de marcher, les autres postes ne le sauront qu'après leur
/// synchronisation, et seul un administrateur peut réinitialiser en cas d'oubli — puis un résultat dans un bandeau, jamais à côté du bouton.
/// Chaque échec a son message propre ; aucun texte technique n'atteint l'écran.</summary>
public sealed partial class ChangementMotDePasseViewModel : SectionParametresViewModelBase
{
    public const string MessageReussite =
        "Votre mot de passe a été modifié. Sur les autres postes, le nouveau mot de passe sera pris en compte à leur prochaine synchronisation.";

    public const string MessageEchecInattendu = "Le mot de passe n'a pas pu être modifié. Votre ancien mot de passe reste valable. Réessayez.";

    public const string TitreConfirmation = "Changer votre mot de passe ?";

    public const string TexteConfirmation =
        "Votre ancien mot de passe cessera de fonctionner. Sur les autres postes, le nouveau sera pris en compte après leur prochaine synchronisation. "
        + "Si vous l'oubliez, seul un administrateur pourra le réinitialiser.";

    private readonly IUtilisateurRepository _utilisateurs;
    private readonly IServiceModal _modal;
    private bool _reinitialisationEnCours;

    public ChangementMotDePasseViewModel(IUtilisateurRepository utilisateurs, IServiceModal? modal = null)
    {
        _utilisateurs = utilisateurs;
        _modal = modal ?? ServiceModal.Instance;
        Criteres = ReglesMotDePasse.Evaluer(null);
    }

    [ObservableProperty]
    public partial string MotDePasseActuel { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? MotDePasseActuelErreur { get; set; }

    [ObservableProperty]
    public partial string NouveauMotDePasse { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NouveauMotDePasseErreur { get; set; }

    [ObservableProperty]
    public partial string ConfirmationNouveauMotDePasse { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? ConfirmationNouveauMotDePasseErreur { get; set; }

    /// <summary>L'identifiant de l'utilisateur, posé par le conteneur une fois son profil lu : le nouveau mot de passe ne doit pas le contenir.</summary>
    [ObservableProperty]
    public partial string? Identifiant { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    /// <summary>Les critères du nouveau mot de passe, recalculés à chaque frappe.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<CritereMotDePasse> Criteres { get; set; }

    partial void OnMotDePasseActuelChanged(string value)
    {
        MotDePasseActuelErreur = null;
        RecalculerCriteres();
        SurSaisie();
    }

    partial void OnNouveauMotDePasseChanged(string value)
    {
        NouveauMotDePasseErreur = null;
        RecalculerCriteres();
        SurSaisie();
    }

    partial void OnConfirmationNouveauMotDePasseChanged(string value)
    {
        ConfirmationNouveauMotDePasseErreur = null;
        SurSaisie();
    }

    partial void OnIdentifiantChanged(string? value) => RecalculerCriteres();

    private void RecalculerCriteres() => Criteres = ReglesMotDePasse.Evaluer(NouveauMotDePasse, MotDePasseActuel, Identifiant);

    /// <summary>Un résultat (succès ou échec) ne reste pas affiché quand l'utilisateur recommence à saisir : il décrivait la tentative précédente.</summary>
    private void SurSaisie()
    {
        if (!_reinitialisationEnCours)
        {
            EffacerMessages();
        }
    }

    public override Task ChargerAsync()
    {
        Reinitialiser();
        return Task.CompletedTask;
    }

    /// <summary>Vide les champs, les erreurs et le résultat : à l'entrée dans l'onglet, en le quittant et après un succès. Un mot de passe ne reste pas en mémoire plus longtemps que nécessaire.</summary>
    public void Reinitialiser()
    {
        _reinitialisationEnCours = true;
        try
        {
            MotDePasseActuel = string.Empty;
            NouveauMotDePasse = string.Empty;
            ConfirmationNouveauMotDePasse = string.Empty;
            MotDePasseActuelErreur = null;
            NouveauMotDePasseErreur = null;
            ConfirmationNouveauMotDePasseErreur = null;
            EffacerMessages();
        }
        finally
        {
            _reinitialisationEnCours = false;
        }
    }

    [RelayCommand]
    private async Task ChangerAsync()
    {
        if (EstEnCours)
        {
            return;
        }

        EffacerMessages();

        MotDePasseActuelErreur = string.IsNullOrEmpty(MotDePasseActuel) ? "Saisissez votre mot de passe actuel." : null;
        NouveauMotDePasseErreur = ReglesMotDePasse.Valider(NouveauMotDePasse, MotDePasseActuel, Identifiant).Erreur(ReglesMotDePasse.ChampNouveau);
        // La confirmation n'est jugée que si le nouveau mot de passe est bon : deux messages en même temps noieraient le premier.
        ConfirmationNouveauMotDePasseErreur = NouveauMotDePasseErreur is null ? ReglesMotDePasse.ErreurConfirmation(NouveauMotDePasse, ConfirmationNouveauMotDePasse) : null;

        if (MotDePasseActuelErreur is not null || NouveauMotDePasseErreur is not null || ConfirmationNouveauMotDePasseErreur is not null)
        {
            return;
        }

        try
        {
            var confirme = await _modal.ConfirmerAsync(TitreConfirmation, TexteConfirmation, _ => Task.CompletedTask, texteConfirmer: "Changer le mot de passe");
            if (!confirme)
            {
                return;
            }
        }
        catch (System.Exception ex)
        {
            // Une autre modale est déjà ouverte, par exemple : on ne change rien, on le dit.
            Echouer(Traduire(ex, MessageEchecInattendu));
            return;
        }

        EstEnCours = true;
        try
        {
            await _utilisateurs.ChangerMonMotDePasseAsync(new ChangerMotDePasseApiRequest(MotDePasseActuel, NouveauMotDePasse), CancellationToken.None);
            Reinitialiser();
            Reussir(MessageReussite);
        }
        catch (System.Exception ex)
        {
            Echouer(Traduire(ex, MessageEchecInattendu));
        }
        finally
        {
            EstEnCours = false;
        }
    }
}
