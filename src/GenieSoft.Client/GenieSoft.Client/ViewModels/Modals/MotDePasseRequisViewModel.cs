using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Confirmation par mot de passe retapé d'un geste qui change des résultats officiels (évaluation verrouillée, RAPPORT.md §164) :
/// annuler ou rétablir l'évaluation, neutraliser ou rétablir une note. Reste ouverte sur un mauvais mot de passe (message sur place,
/// champ vidé) ; le mot de passe n'est jamais gardé après l'essai.</summary>
public sealed partial class MotDePasseRequisViewModel : ModalViewModelBase<bool>
{
    private readonly Func<string, CancellationToken, Task> _action;

    public MotDePasseRequisViewModel(string titre, string consigne, string nomUtilisateur, string texteConfirmer, Func<string, CancellationToken, Task> action)
    {
        _action = action;
        Titre = titre;
        Consigne = consigne;
        Utilisateur = nomUtilisateur;
        TexteConfirmer = texteConfirmer;
    }

    public string Titre { get; }
    public string Consigne { get; }
    public string Utilisateur { get; }
    public string TexteConfirmer { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeutConfirmer))]
    public partial string MotDePasse { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeutConfirmer))]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public bool PeutConfirmer => !EstEnCours && MotDePasse.Length > 0;

    [RelayCommand]
    private async Task ConfirmerAsync()
    {
        if (!PeutConfirmer) return;
        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _action(MotDePasse, CancellationToken.None);
            MotDePasse = string.Empty;
            Fermer(true);
        }
        catch (Exception ex) when (ex is DomainException or AppelApiEchoueException)
        {
            MessageErreur = ex.Message;
            MotDePasse = string.Empty;
        }
        catch (Exception ex)
        {
            MessageErreur = $"Le geste n'a pas abouti : rien n'a été modifié. {TraducteurErreurs.VersMessageHumain(ex)}";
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
        Fermer(false);
    }
}
