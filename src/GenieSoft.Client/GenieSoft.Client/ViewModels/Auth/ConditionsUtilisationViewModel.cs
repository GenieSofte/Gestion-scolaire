using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Domain.Exceptions;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Auth;

/// <summary>Écran montré juste après la connexion (et après le changement du mot de passe temporaire) tant que l'utilisateur n'a pas
/// accepté la version en vigueur des conditions d'utilisation (articles 1 et 14). Accepter mène au tableau de bord ; refuser ferme
/// la session (MainViewModel).</summary>
public sealed partial class ConditionsUtilisationViewModel : ViewModelBase
{
    public const string MessageEchecEnregistrement =
        "Votre acceptation n'a pas pu être enregistrée sur ce poste. Réessayez ; si le problème continue, contactez l'administrateur de votre établissement.";

    private readonly IServiceConditionsUtilisation _service;
    private readonly IServiceModal _modal;

    public ConditionsUtilisationViewModel()
        : this(ConteneurApplication.Fournisseur.GetService<IServiceConditionsUtilisation>() ?? new ServiceConditionsUtilisationLocal(), ServiceModal.Instance)
    {
    }

    public ConditionsUtilisationViewModel(IServiceConditionsUtilisation service, IServiceModal modal)
    {
        _service = service;
        _modal = modal;
        Blocs = TexteJuridique.Analyser(DocumentsLegauxClient.ConditionsUtilisation);
    }

    public IReadOnlyList<BlocJuridique> Blocs { get; }

    public string TexteVersion => $"Version du {DocumentsLegauxClient.DateConditionsUtilisation}";

    public string Salutation => SessionUtilisateur.NomComplet is { Length: > 0 } nom
        ? $"{nom}, avant d'utiliser GénieSchool, lisez et acceptez ses conditions d'utilisation."
        : "Avant d'utiliser GénieSchool, lisez et acceptez ses conditions d'utilisation.";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AccepterCommand))]
    public partial bool ConditionsLuesEtAcceptees { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AccepterCommand))]
    public partial bool EnregistrementEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public event EventHandler? ConditionsAcceptees;

    public event EventHandler? ConditionsRefusees;

    private bool PeutAccepter() => ConditionsLuesEtAcceptees && !EnregistrementEnCours;

    [RelayCommand(CanExecute = nameof(PeutAccepter))]
    private async Task AccepterAsync()
    {
        MessageErreur = null;
        EnregistrementEnCours = true;
        try
        {
            await _service.AccepterAsync(CancellationToken.None);
            ConditionsAcceptees?.Invoke(this, EventArgs.Empty);
        }
        catch (DomainException ex)
        {
            MessageErreur = ex.Message;
        }
        catch (Exception)
        {
            MessageErreur = MessageEchecEnregistrement;
        }
        finally
        {
            EnregistrementEnCours = false;
        }
    }

    [RelayCommand]
    private void Refuser() => ConditionsRefusees?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private Task LirePolitiqueConfidentialiteAsync() => _modal.OuvrirAsync(DocumentLegalViewModel.PolitiqueConfidentialite());
}
