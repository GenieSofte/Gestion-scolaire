using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>
/// Socle commun aux sections de Paramètres &gt; Académique (RAPPORT.md §96, Phase 1) et Frais de scolarité (RAPPORT.md §100, Phase 1), renommé en
/// conséquence : le résultat de la DERNIÈRE action s'affiche
/// dans une bannière en haut de la section (jamais en petit texte au bas d'une longue carte, hors de l'écran), un échec de
/// chargement verrouille les formulaires (on ne crée pas de doublon à l'aveugle) avec un bouton « Réessayer », et aucun message
/// technique n'atteint l'utilisateur : une exception inattendue donne le message PROPRE À L'OPTION concernée.
/// </summary>
public abstract partial class SectionParametresViewModelBase : ViewModelBase
{
    /// <summary>Non nul uniquement après une action réussie — jamais en même temps que <see cref="MessageErreur"/>.</summary>
    [ObservableProperty]
    public partial string? MessageSucces { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    [ObservableProperty]
    public partial bool EstEnCoursChargement { get; set; }

    /// <summary>Vrai sur un écran étroit (posé par le conteneur de l'onglet : <see cref="ParametresAcademiqueViewModel"/> ou <see cref="ParametresFraisViewModel"/>) : les colonnes se rangent l'une sous l'autre.</summary>
    [ObservableProperty]
    public partial bool EstCompact { get; set; }

    /// <summary>Vrai si les données n'ont pas pu être lues : les formulaires de création sont alors verrouillés.</summary>
    [ObservableProperty]
    public partial bool ChargementEchoue { get; set; }

    [ObservableProperty]
    public partial string? ErreurChargement { get; set; }

    partial void OnMessageSuccesChanged(string? value)
    {
        if (value is not null) ServiceNotifications.Instance.Succes(value);
        SurChangementMessages();
    }

    partial void OnMessageErreurChanged(string? value)
    {
        if (value is not null) ServiceNotifications.Instance.Echec(value);
        SurChangementMessages();
    }

    /// <summary>Permet à une section de réagir à l'apparition ou à la disparition d'un message de résultat.</summary>
    protected virtual void SurChangementMessages()
    {
    }

    /// <summary>Charge (ou recharge) les données de la section. Appelée à l'ouverture, après chaque action et par « Réessayer ».</summary>
    public abstract Task ChargerAsync();

    [RelayCommand]
    private Task ReessayerChargementAsync() => ChargerAsync();

    protected void Reussir(string message)
    {
        MessageErreur = null;
        MessageSucces = message;
    }

    protected void Echouer(string message)
    {
        MessageSucces = null;
        MessageErreur = message;
    }

    protected void EffacerMessages()
    {
        MessageSucces = null;
        MessageErreur = null;
    }

    /// <summary>Message à afficher pour une exception : celui d'une règle métier ou du serveur tel quel (déjà rédigé pour
    /// l'utilisateur), sinon le message de repli PROPRE à l'option concernée — jamais le texte de l'exception.</summary>
    protected static string Traduire(Exception exception, string repli) => exception switch
    {
        DomainException or AppelApiEchoueException => exception.Message,
        _ => repli,
    };

    /// <summary>Exécute le chargement d'une section en gérant l'indicateur d'attente et le verrouillage en cas d'échec.</summary>
    protected async Task ChargerAvecVerrouAsync(Func<Task> chargement, string messageEchec)
    {
        EstEnCoursChargement = true;
        ChargementEchoue = false;
        ErreurChargement = null;
        try
        {
            await chargement();
        }
        catch (Exception ex)
        {
            ChargementEchoue = true;
            ErreurChargement = Traduire(ex, messageEchec);
        }
        finally
        {
            EstEnCoursChargement = false;
            SurChargementTermine();
        }
    }

    /// <summary>Permet à une section de recalculer ses états dérivés (formulaire modifiable, listes vides…) après un chargement.</summary>
    protected virtual void SurChargementTermine()
    {
    }

    /// <summary>Phrase terminée par un point : un message d'un service peut ne pas en avoir.</summary>
    protected static string Phrase(string texte)
    {
        var propre = texte.Trim();
        return propre.EndsWith('.') || propre.EndsWith('!') || propre.EndsWith('?') ? propre : propre + ".";
    }
}
