using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Une classe cochable de la modale "Créer la session" — l'élève
/// n'est jamais listé ici, seule sa classe : la liste des candidats est
/// constituée côté serveur (tout élève actif inscrit dans les classes
/// cochées, voir CreerSessionExamenHandler).</summary>
public sealed partial class ClasseChoixLigne : ObservableObject
{
    public Guid Id { get; }
    public string Nom { get; }

    [ObservableProperty]
    public partial bool EstCochee { get; set; }

    public ClasseChoixLigne(Guid id, string nom)
    {
        Id = id;
        Nom = nom;
    }
}

/// <summary>
/// Modale "Créer la session" (2026-09-21, ExamensView ; dynamisée le
/// 2026-10-06, audit §59) : constitue une session pour l'année scolaire
/// active. Ne propose plus la liste complète des classes de l'année : seules
/// les classes dont le niveau est associé à ce type d'examen
/// (NiveauClasse.TypeExamenAssocie, paramétré par
/// établissement) sont cochables — le choix PARMI elles reste un geste
/// humain. Validation vivante : l'erreur "Choisissez au moins une classe"
/// apparaît/disparaît en direct à chaque coche/décoche dès la première
/// tentative, et le bouton "Créer la session" est désactivé tant qu'aucune
/// classe n'est cochée (CanExecute), pas seulement pendant l'appel réseau.
/// </summary>
public sealed partial class NouvelleSessionExamenViewModel : ModalViewModelBase<bool>
{
    private readonly TypeExamenApi _type;
    private readonly Guid _anneeScolaireId;
    private readonly ISessionExamenRepository _service;
    private bool _aTenteDeCreer;

    public string TitreType { get; }
    public IReadOnlyList<ClasseChoixLigne> Classes { get; }

    [ObservableProperty]
    public partial string? Erreur { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public NouvelleSessionExamenViewModel(
        TypeExamenApi type, string titreType, Guid anneeScolaireId, IReadOnlyList<ClasseApiDto> classesEligibles, ISessionExamenRepository service)
    {
        _type = type;
        TitreType = titreType;
        _anneeScolaireId = anneeScolaireId;
        _service = service;
        Classes = classesEligibles
            .OrderBy(c => c.Nom, StringComparer.Ordinal)
            .Select(c => new ClasseChoixLigne(c.Id, c.Nom))
            .ToList();

        foreach (var classe in Classes)
        {
            classe.PropertyChanged += (_, _) =>
            {
                if (_aTenteDeCreer) RevaliderClasses();
                CreerCommand.NotifyCanExecuteChanged();
            };
        }
    }

    private bool AuMoinsUneClasseCochee => Classes.Any(c => c.EstCochee);

    private void RevaliderClasses() => Erreur = AuMoinsUneClasseCochee ? null : "Choisissez au moins une classe.";

    private bool PeutCreer => AuMoinsUneClasseCochee && !EstEnCours;

    partial void OnEstEnCoursChanged(bool value) => CreerCommand.NotifyCanExecuteChanged();

    [RelayCommand(CanExecute = nameof(PeutCreer))]
    private async Task CreerAsync()
    {
        _aTenteDeCreer = true;
        RevaliderClasses();
        if (Erreur is not null) return;

        var classeIds = Classes.Where(c => c.EstCochee).Select(c => c.Id).ToList();

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _service.CreerSessionExamenAsync(new CreerSessionExamenApiRequest(_type, _anneeScolaireId, classeIds), CancellationToken.None);
            Fermer(true);
        }
        catch (DomainException ex)
        {
            MessageErreur = $"Impossible de créer la session : {ex.Message}";
        }
        catch (AppelApiEchoueException ex)
        {
            MessageErreur = $"Impossible de créer la session : {ex.Message}";
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            MessageErreur = $"Impossible de créer la session : {TraducteurErreurs.VersMessageHumain(ex)}";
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
