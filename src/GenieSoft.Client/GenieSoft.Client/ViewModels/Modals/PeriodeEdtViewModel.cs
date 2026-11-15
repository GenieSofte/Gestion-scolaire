using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Modale « Nouvelle période » / « Modifier la période » de l'emploi du temps : dates et libellé facultatif.
/// Même gabarit qu'AnnulerDepenseView ; les règles (dans l'année, sans chevauchement) restent celles d'IServicePeriodesEdt.</summary>
public sealed partial class PeriodeEdtViewModel : ModalViewModelBase<bool>
{
    private readonly IServicePeriodesEdt _service;
    private readonly Guid _classeId;
    private readonly Guid _anneeScolaireId;
    private readonly Guid? _periodeId;

    public string Titre => _periodeId is null ? "Nouvelle période d'emploi du temps" : "Modifier la période";
    public string LibelleBouton => _periodeId is null ? "Créer la période" : "Enregistrer";

    /// <summary>Id de la période créée (ou modifiée), pour que l'écran s'y place.</summary>
    public Guid? PeriodeId { get; private set; }

    [ObservableProperty] public partial DateTimeOffset? DateDebut { get; set; }
    [ObservableProperty] public partial DateTimeOffset? DateFin { get; set; }
    [ObservableProperty] public partial string? Libelle { get; set; }
    [ObservableProperty] public partial string? MessageErreur { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConfirmerCommand))]
    public partial bool EstEnCours { get; set; }

    public PeriodeEdtViewModel(IServicePeriodesEdt service, Guid classeId, Guid anneeScolaireId, DateTime debut, DateTime fin, string? libelle, Guid? periodeId = null)
    {
        _service = service;
        _classeId = classeId;
        _anneeScolaireId = anneeScolaireId;
        _periodeId = periodeId;
        DateDebut = new DateTimeOffset(debut.Date);
        DateFin = new DateTimeOffset(fin.Date);
        Libelle = libelle;
    }

    private bool PeutConfirmer => !EstEnCours;

    [RelayCommand(CanExecute = nameof(PeutConfirmer))]
    private async Task ConfirmerAsync()
    {
        if (DateDebut is null || DateFin is null) { MessageErreur = "Choisissez la date de début et la date de fin."; return; }
        if (DateFin.Value.Date < DateDebut.Value.Date) { MessageErreur = "La date de fin ne peut pas précéder la date de début."; return; }

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            if (_periodeId is { } id)
            {
                await _service.ModifierPeriodeAsync(id, DateDebut.Value.Date, DateFin.Value.Date, Libelle, CancellationToken.None);
                PeriodeId = id;
            }
            else
            {
                PeriodeId = await _service.CreerPeriodeAsync(_classeId, _anneeScolaireId, DateDebut.Value.Date, DateFin.Value.Date, Libelle, CancellationToken.None);
            }

            Fermer(true);
        }
        catch (Exception ex) when (ErreursOperation.EstAttendue(ex, CancellationToken.None))
        {
            MessageErreur = ErreursOperation.MessagePourUtilisateur(ex);
        }
        finally
        {
            EstEnCours = false;
        }
    }

    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnCours) Fermer(false);
    }
}
