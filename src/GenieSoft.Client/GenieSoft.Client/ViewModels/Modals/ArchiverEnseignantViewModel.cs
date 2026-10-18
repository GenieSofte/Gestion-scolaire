using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Enseignants;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Modale « Archiver un enseignant » (RAPPORT.md §108). Avant, un simple « Désactiver cet enseignant ? / Annuler / Désactiver » : aucune conséquence annoncée.
/// Les constats (titulaire de N classes, créneaux d'emploi du temps, évaluations en brouillon, absences en attente) viennent de la base, jamais supposés. Ils n'EMPÊCHENT rien :
/// l'archivage est réversible, il faut seulement que l'utilisateur sache ce qui reste à réaffecter.</summary>
public sealed partial class ArchiverEnseignantViewModel : ModalViewModelBase<bool>
{
    private readonly EnseignantLigne _enseignant;
    private readonly IEnseignantRepository _enseignants;

    public ArchiverEnseignantViewModel(EnseignantLigne enseignant, IReadOnlyList<string> constats, IEnseignantRepository enseignants)
    {
        _enseignant = enseignant;
        _enseignants = enseignants;
        Constats = constats;
    }

    public string Titre => $"Archiver {_enseignant.Nom}";

    public string Consigne =>
        "Le dossier restera consultable et pourra être réactivé à tout moment. Cet enseignant ne sera plus proposé pour de nouvelles affectations, emplois du temps ni stages ; ses classes, notes et documents sont conservés.";

    /// <summary>Ce que l'utilisateur doit savoir avant de confirmer.</summary>
    public IReadOnlyList<string> Constats { get; }

    public bool ADesConstats => Constats.Count > 0;

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    [RelayCommand]
    private async Task ConfirmerAsync()
    {
        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _enseignants.ChangerStatutActifEnseignantAsync(_enseignant.Id, false, CancellationToken.None);
            Fermer(true);
        }
        catch (Exception ex) when (ex is DomainException or AppelApiEchoueException)
        {
            // Ces deux exceptions portent un message écrit pour l'utilisateur (droit refusé, enseignant introuvable…).
            MessageErreur = $"Impossible d'archiver {_enseignant.Nom} : {ex.Message}";
        }
        catch (Exception)
        {
            MessageErreur = $"L'archivage de {_enseignant.Nom} n'a pas abouti. Aucune modification n'a été enregistrée. Réessayez.";
        }
        finally
        {
            EstEnCours = false;
        }
    }

    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnCours)
        {
            Fermer(false);
        }
    }
}
