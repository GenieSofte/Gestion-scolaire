using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Modale "Modifier un type d'évaluation" (refonte Paramètres,
/// 2026-09-21) — réservée aux types propres à l'établissement (jamais un
/// type système, voir TypeEvaluation.Modifier côté Domain), via
/// PUT /api/types-evaluation/{id}.</summary>
public sealed partial class ModifierTypeEvaluationViewModel : ModalViewModelBase<bool>
{
    private readonly Guid _typeEvaluationId;
    private readonly ITypeEvaluationRepository _serviceTypesEvaluation;

    [ObservableProperty]
    public partial string Code { get; set; }

    [ObservableProperty]
    public partial string? CodeErreur { get; set; }

    [ObservableProperty]
    public partial string Libelle { get; set; }

    [ObservableProperty]
    public partial string? LibelleErreur { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public ModifierTypeEvaluationViewModel(TypeEvaluationApiDto type, ITypeEvaluationRepository serviceTypesEvaluation)
    {
        _typeEvaluationId = type.Id;
        _serviceTypesEvaluation = serviceTypesEvaluation;

        Code = type.Code;
        Libelle = type.Libelle;
    }

    [RelayCommand]
    private async Task EnregistrerAsync()
    {
        CodeErreur = string.IsNullOrWhiteSpace(Code) ? "Le code est obligatoire." : null;
        LibelleErreur = string.IsNullOrWhiteSpace(Libelle) ? "Le libellé est obligatoire." : null;
        if (CodeErreur is not null || LibelleErreur is not null) return;

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _serviceTypesEvaluation.ModifierTypeEvaluationAsync(_typeEvaluationId, new ModifierTypeEvaluationApiRequest(Code, Libelle), CancellationToken.None);
            Fermer(true);
        }
        catch (AppelApiEchoueException ex)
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

    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnCours) Fermer(false);
    }
}
