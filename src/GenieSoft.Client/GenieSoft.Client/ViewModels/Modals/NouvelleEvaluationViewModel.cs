using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>
/// Modale "Ajouter une évaluation" (2026-09-20) — crée une colonne réelle du
/// tableau de saisie (NotesView), remplace le modal
/// #modal-nouvelle-evaluation de la maquette : POST /api/evaluations pour la
/// combinaison Classe/Matière/Période/Enseignant déjà sélectionnée dans
/// l'écran (transmise au constructeur, jamais reproposée ici).
///
/// Le coefficient par défaut par type (Interrogation=1, Devoir=1, Devoir
/// commun=1, Devoir de maison=1, Composition=2, Examen=2, notes.html:227-234)
/// n'a aucune contrepartie côté Api (TypeEvaluationDto ne porte pas de
/// coefficient par défaut) : reproduit ici comme simple convenance de
/// préremplissage client, modifiable, exactement comme la maquette d'origine.
/// </summary>
public sealed partial class NouvelleEvaluationViewModel : ModalViewModelBase<bool>
{
    private static readonly Dictionary<string, decimal> CoefficientsParDefaut = new(StringComparer.OrdinalIgnoreCase)
    {
        ["INTERRO"] = 1m,
        ["DEVOIR"] = 1m,
        ["DEVOIR_COMMUN"] = 1m,
        ["DEVOIR_MAISON"] = 1m,
        ["COMPOSITION"] = 2m,
        ["EXAMEN"] = 2m,
    };

    private readonly Guid _periodeId;
    private readonly Guid _classeId;
    private readonly Guid _matiereId;
    private readonly Guid _enseignantId;
    private readonly IEvaluationRepository _serviceEvaluations;

    public IReadOnlyList<TypeEvaluationApiDto> TypesDisponibles { get; }

    [ObservableProperty]
    public partial TypeEvaluationApiDto? TypeSelectionne { get; set; }

    [ObservableProperty]
    public partial string? TypeErreur { get; set; }

    [ObservableProperty]
    public partial string Nom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NomErreur { get; set; }

    [ObservableProperty]
    public partial decimal? NoteMaximale { get; set; } = 20m;

    [ObservableProperty]
    public partial decimal? Coefficient { get; set; } = 1m;

    [ObservableProperty]
    public partial DateTimeOffset? DateEvaluation { get; set; } = DateTimeOffset.Now;

    [ObservableProperty]
    public partial string? DateErreur { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    partial void OnTypeSelectionneChanged(TypeEvaluationApiDto? value)
    {
        if (value is not null && CoefficientsParDefaut.TryGetValue(value.Code, out var coefficient))
            Coefficient = coefficient;
    }

    public NouvelleEvaluationViewModel(
        Guid periodeId, Guid classeId, Guid matiereId, Guid enseignantId,
        IReadOnlyList<TypeEvaluationApiDto> typesDisponibles, IEvaluationRepository serviceEvaluations)
    {
        _periodeId = periodeId;
        _classeId = classeId;
        _matiereId = matiereId;
        _enseignantId = enseignantId;
        _serviceEvaluations = serviceEvaluations;
        TypesDisponibles = typesDisponibles;
    }

    [RelayCommand]
    private async Task CreerAsync()
    {
        TypeErreur = TypeSelectionne is null ? "Sélectionnez un type d'évaluation." : null;
        NomErreur = string.IsNullOrWhiteSpace(Nom) ? "Le nom de l'évaluation est obligatoire." : null;
        DateErreur = DateEvaluation is null ? "La date est obligatoire." : null;

        if (TypeErreur is not null || NomErreur is not null || DateErreur is not null)
        {
            return;
        }

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _serviceEvaluations.CreerEvaluationAsync(
                new CreerEvaluationApiRequest(
                    _periodeId, _classeId, _matiereId, _enseignantId, TypeSelectionne!.Id,
                    Nom, DateEvaluation!.Value.DateTime, NoteMaximale, Coefficient),
                CancellationToken.None);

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
