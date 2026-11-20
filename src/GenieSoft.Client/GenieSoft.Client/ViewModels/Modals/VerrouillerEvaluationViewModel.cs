using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Ce que fait le bouton du bas de l'écran de saisie pour l'évaluation affichée.</summary>
public enum ModeVerrouillage
{
    /// <summary>Soumettre puis valider (la personne détient les deux droits) : l'évaluation est verrouillée.</summary>
    Verrouiller,

    /// <summary>Soumettre seulement (l'enseignant n'a pas le droit de valider) : elle attend la direction.</summary>
    Soumettre,

    /// <summary>Valider une évaluation déjà soumise (la direction).</summary>
    Valider,
}

/// <summary>Modale de verrouillage d'une évaluation (RAPPORT.md §110, lot 1E) avec le RÉCAPITULATIF obligatoire : nombre de notes, d'absents (comptés 0), de manquantes (non comptées), moyenne. Avant : « « X » ne pourra
/// plus être modifiée » et rien d'autre. Le verrouillage est irréversible en Phase 1 ; la modale le dit. Reste ouverte pendant l'action et montre l'échec sur place, en français, sans détail technique.</summary>
public sealed partial class VerrouillerEvaluationViewModel : ModalViewModelBase<bool>
{
    private readonly Func<CancellationToken, Task> _action;
    private readonly string _messageEchec;

    public VerrouillerEvaluationViewModel(
        ModeVerrouillage mode, string nomEvaluation, IReadOnlyList<string> recapitulatif, IReadOnlyList<string> avertissements,
        Func<CancellationToken, Task> action)
    {
        _action = action;
        Recapitulatif = recapitulatif;
        Avertissements = avertissements;
        // Soumettre reste réversible (l'évaluation reste modifiable) : la case n'est exigée que pour ce qui fige les notes.
        VerificationExigee = mode != ModeVerrouillage.Soumettre;
        TexteVerification = avertissements.Count > 0
            ? "J'ai vérifié les notes, et je confirme que les élèves signalés resteront sans note."
            : "J'ai vérifié les notes une par une.";

        (Titre, Consigne, TexteConfirmer, _messageEchec) = mode switch
        {
            ModeVerrouillage.Soumettre => (
                $"Soumettre « {nomEvaluation} » à validation ?",
                "L'évaluation sera transmise à la direction pour validation. Elle reste modifiable tant qu'elle n'est pas validée.",
                "Soumettre",
                $"La soumission de « {nomEvaluation} » n'a pas abouti. L'évaluation reste modifiable. Réessayez."),
            ModeVerrouillage.Valider => (
                $"Valider « {nomEvaluation} » ?",
                "Après validation, ces notes comptent dans les moyennes officielles. Pour corriger ensuite, il faudra la rouvrir avec un mot de passe et un motif.",
                "Valider",
                $"La validation de « {nomEvaluation} » n'a pas abouti. L'évaluation reste modifiable. Réessayez."),
            _ => (
                $"Verrouiller « {nomEvaluation} » ?",
                "Après verrouillage, ces notes comptent dans les moyennes officielles. Pour corriger ensuite, il faudra la rouvrir avec un mot de passe et un motif.",
                "Verrouiller",
                $"Le verrouillage de « {nomEvaluation} » n'a pas abouti. L'évaluation reste modifiable. Réessayez."),
        };
    }

    public string Titre { get; }
    public string Consigne { get; }
    public string TexteConfirmer { get; }

    /// <summary>« 28 notes saisies », « 2 absents (comptés 0) », « 1 manquante (non comptée) », « Moyenne de l'évaluation : 12,4 / 20 ».</summary>
    public IReadOnlyList<string> Recapitulatif { get; }

    /// <summary>Ce qui mérite attention sans bloquer (« 3 élèves n'ont pas de note : elles ne compteront pas »).</summary>
    public IReadOnlyList<string> Avertissements { get; }

    public bool AvertissementsPresents => Avertissements.Count > 0;

    /// <summary>« J'ai vérifié » : un geste conscient avant de figer les notes, au lieu d'un clic réflexe (RAPPORT.md §162).</summary>
    public bool VerificationExigee { get; }

    public string TexteVerification { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeutConfirmer))]
    public partial bool NotesVerifiees { get; set; }

    public bool PeutConfirmer => !EstEnCours && (!VerificationExigee || NotesVerifiees);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeutConfirmer))]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    [RelayCommand]
    private async Task ConfirmerAsync()
    {
        if (!PeutConfirmer) return;
        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _action(CancellationToken.None);
            Fermer(true);
        }
        catch (Exception ex) when (ex is DomainException or AppelApiEchoueException)
        {
            // Ces deux exceptions portent un message écrit pour l'utilisateur (droit refusé, évaluation introuvable…).
            MessageErreur = ex.Message;
        }
        catch (Exception)
        {
            MessageErreur = _messageEchec;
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
