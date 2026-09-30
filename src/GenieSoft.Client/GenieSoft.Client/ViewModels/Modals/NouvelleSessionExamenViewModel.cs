using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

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
/// Modale "Créer la session" (2026-09-21, ExamensView) : constitue une
/// session BEPC ou Baccalauréat pour l'année scolaire active. Le choix des
/// classes reste un geste humain — voir le commentaire de tête de
/// SessionExamenPanneauViewModel — donc cette modale propose la liste
/// complète des classes de l'année et laisse l'utilisateur cocher les
/// siennes plutôt que de deviner un filtrage par niveau.
/// </summary>
public sealed partial class NouvelleSessionExamenViewModel : ModalViewModelBase<bool>
{
    private readonly TypeExamenApi _type;
    private readonly Guid _anneeScolaireId;
    private readonly ISessionExamenRepository _service;

    public string TitreType { get; }
    public IReadOnlyList<ClasseChoixLigne> Classes { get; }

    [ObservableProperty]
    public partial string? Erreur { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public NouvelleSessionExamenViewModel(
        TypeExamenApi type, string titreType, Guid anneeScolaireId, IReadOnlyList<ClasseApiDto> classesDisponibles, ISessionExamenRepository service)
    {
        _type = type;
        TitreType = titreType;
        _anneeScolaireId = anneeScolaireId;
        _service = service;
        Classes = classesDisponibles
            .OrderBy(c => c.Nom, StringComparer.Ordinal)
            .Select(c => new ClasseChoixLigne(c.Id, c.Nom))
            .ToList();
    }

    [RelayCommand]
    private async Task CreerAsync()
    {
        var classeIds = Classes.Where(c => c.EstCochee).Select(c => c.Id).ToList();
        Erreur = classeIds.Count == 0 ? "Choisissez au moins une classe." : null;
        if (Erreur is not null) return;

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _service.CreerSessionExamenAsync(new CreerSessionExamenApiRequest(_type, _anneeScolaireId, classeIds), CancellationToken.None);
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
