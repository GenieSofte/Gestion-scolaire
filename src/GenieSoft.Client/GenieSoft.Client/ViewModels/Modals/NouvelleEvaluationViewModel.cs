using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Notes;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;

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
///
/// RAPPORT.md §110 (lot 1B, D1) : tous les champs sont désormais contrôlés par les MÊMES règles du Domaine que le serveur et la voie locale
/// (<see cref="ReglesEvaluation"/> : nom, barème, coefficient, date comprise dans la période), chacun avec son message sous le champ ; une erreur du
/// Domaine ou de l'Api s'affiche avec son message, une autre panne avec un message générique — jamais de texte technique. Le résultat est l'IDENTIFIANT de
/// l'évaluation créée (null si annulé), pour que l'écran la sélectionne aussitôt.
/// </summary>
public sealed partial class NouvelleEvaluationViewModel : ModalViewModelBase<Guid?>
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
    private readonly DateTime? _debutPeriode;
    private readonly DateTime? _finPeriode;

    /// <summary>Évaluation modifiée ; null en création (RAPPORT.md §114, S8 : « Modifier l'évaluation » enfin branché).</summary>
    private readonly Guid? _evaluationModifiee;

    /// <summary>Vrai en modification : le type n'est plus modifiable (la requête de modification ne le porte pas).</summary>
    public bool EstModification => _evaluationModifiee is not null;

    public bool TypeModifiable => !EstModification;

    public string Titre => EstModification ? "Modifier l'évaluation" : "Ajouter une évaluation";

    public string Explication => EstModification
        ? "Corrigez l'intitulé, la date, le barème ou le poids. Les notes déjà saisies sont conservées ; elles doivent rester comprises dans le barème."
        : "L'évaluation rejoint la liste des évaluations de la classe. Sa note maximale (le barème) borne les notes saisies ; son poids compte dans la moyenne (poids 2 = la note compte deux fois).";

    public string LibelleValider => EstModification ? "Enregistrer les modifications" : "Ajouter l'évaluation";

    public IReadOnlyList<TypeEvaluationApiDto> TypesDisponibles { get; }

    /// <summary>« Période : du 01/09/2026 au 15/12/2026 » (la date de l'évaluation doit y tenir), ou null si les bornes sont inconnues.</summary>
    public string? RappelPeriode { get; }

    public bool ARappelPeriode => RappelPeriode is not null;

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
    public partial string? NoteMaximaleErreur { get; set; }

    [ObservableProperty]
    public partial decimal? Coefficient { get; set; } = 1m;

    [ObservableProperty]
    public partial string? CoefficientErreur { get; set; }

    /// <summary>Travail 21a : le modèle de bulletin fait une moyenne simple ; le poids ne compterait pas, le champ est donc désactivé et la raison affichée.</summary>
    public bool ModeleSimple { get; init; }

    /// <summary>Le poids ne change que sur un brouillon : une fois soumise, l'évaluation est figée.</summary>
    private readonly bool _evaluationNonBrouillon;

    public bool PoidsModifiable => !ModeleSimple && !_evaluationNonBrouillon;

    public string? AidePoids => ModeleSimple
        ? ViewModels.Notes.NotesViewModel.MessageModeleSimple
        : _evaluationNonBrouillon ? "Le poids ne se change que tant que l'évaluation est en brouillon." : "Poids 2 : la note compte deux fois dans la moyenne.";

    [ObservableProperty]
    public partial DateTimeOffset? DateEvaluation { get; set; }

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
        IReadOnlyList<TypeEvaluationApiDto> typesDisponibles, IEvaluationRepository serviceEvaluations,
        DateTime? debutPeriode = null, DateTime? finPeriode = null)
    {
        _periodeId = periodeId;
        _classeId = classeId;
        _matiereId = matiereId;
        _enseignantId = enseignantId;
        _serviceEvaluations = serviceEvaluations;
        TypesDisponibles = typesDisponibles;
        _debutPeriode = debutPeriode;
        _finPeriode = finPeriode;

        if (debutPeriode is { } debut && finPeriode is { } fin)
        {
            RappelPeriode = $"Période : du {ReglesAnneeScolaire.Formater(debut)} au {ReglesAnneeScolaire.Formater(fin)}.";

            // Aujourd'hui si la période est en cours, sinon le bord le plus proche : la date proposée est toujours valide.
            var aujourdHui = DateTime.Today;
            var proposee = aujourdHui < DatesCalendaires.Normaliser(debut) ? DatesCalendaires.Normaliser(debut)
                : aujourdHui > DatesCalendaires.Normaliser(fin) ? DatesCalendaires.Normaliser(fin)
                : aujourdHui;
            DateEvaluation = new DateTimeOffset(proposee, TimeZoneInfo.Local.GetUtcOffset(proposee));
        }
        else
        {
            DateEvaluation = new DateTimeOffset(DateTime.Today, TimeZoneInfo.Local.GetUtcOffset(DateTime.Today));
        }
    }

    /// <summary>Modale en mode « Modifier l'évaluation » : mêmes champs et mêmes règles, préremplis ; le type est affiché sans être modifiable.</summary>
    public NouvelleEvaluationViewModel(
        EvaluationPuce evaluation, IReadOnlyList<TypeEvaluationApiDto> typesDisponibles, IEvaluationRepository serviceEvaluations,
        DateTime? debutPeriode = null, DateTime? finPeriode = null)
        : this(Guid.Empty, Guid.Empty, Guid.Empty, Guid.Empty, typesDisponibles, serviceEvaluations, debutPeriode, finPeriode)
    {
        _evaluationModifiee = evaluation.Id;
        _evaluationNonBrouillon = !evaluation.EstBrouillon;
        TypeSelectionne = typesDisponibles.FirstOrDefault(t => t.Id == evaluation.TypeEvaluationId);
        Nom = evaluation.Nom;
        NoteMaximale = evaluation.Bareme;
        Coefficient = evaluation.Coefficient;
        DateEvaluation = new DateTimeOffset(evaluation.Date.Date, TimeZoneInfo.Local.GetUtcOffset(evaluation.Date.Date));
    }

    [RelayCommand]
    private async Task CreerAsync()
    {
        // Mêmes règles que le serveur et la voie locale : un seul texte pour chaque champ, où que l'évaluation soit créée ou modifiée.
        var date = DateEvaluation?.Date;
        var regles = ReglesEvaluation.Valider(Nom, NoteMaximale, Coefficient, date, _debutPeriode, _finPeriode);
        TypeErreur = TypeSelectionne is null && !EstModification ? "Sélectionnez un type d'évaluation." : null;
        NomErreur = regles.Erreur(ReglesEvaluation.ChampNom);
        NoteMaximaleErreur = regles.Erreur(ReglesEvaluation.ChampNoteMaximale);
        CoefficientErreur = regles.Erreur(ReglesEvaluation.ChampCoefficient);
        DateErreur = regles.Erreur(ReglesEvaluation.ChampDate);

        if (TypeErreur is not null || !regles.EstValide)
        {
            return;
        }

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            if (_evaluationModifiee is { } idModifie)
            {
                await _serviceEvaluations.ModifierEvaluationAsync(
                    idModifie, new ModifierEvaluationApiRequest(TexteNormalise.Nettoyer(Nom), date!.Value, NoteMaximale, Coefficient),
                    CancellationToken.None);
                Fermer(idModifie);
                return;
            }

            var id = await _serviceEvaluations.CreerEvaluationAsync(
                new CreerEvaluationApiRequest(
                    _periodeId, _classeId, _matiereId, _enseignantId, TypeSelectionne!.Id,
                    TexteNormalise.Nettoyer(Nom), date!.Value, NoteMaximale, Coefficient),
                CancellationToken.None);

            Fermer(id);
        }
        catch (Exception ex) when (ex is DomainException or AppelApiEchoueException)
        {
            // Ces deux exceptions portent un message écrit pour l'utilisateur (droit refusé, date hors période…).
            MessageErreur = ex.Message;
        }
        catch (Exception)
        {
            MessageErreur = EstModification
                ? "L'évaluation n'a pas pu être modifiée. Aucune donnée n'a été changée. Réessayez."
                : "L'évaluation n'a pas pu être créée. Aucune donnée n'a été modifiée. Réessayez.";
        }
        finally
        {
            EstEnCours = false;
        }
    }

    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnCours) Fermer(null);
    }
}
