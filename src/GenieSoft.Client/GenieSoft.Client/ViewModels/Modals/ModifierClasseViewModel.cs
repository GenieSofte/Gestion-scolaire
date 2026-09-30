using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Classes;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>
/// Modale "Modifier une classe" (2026-09-20, première modale à formulaire de
/// ce projet — jusqu'ici seule ConfirmationViewModel existait). Édite les
/// champs réellement mutables d'une classe (Nom, Cycle, Effectif maximum,
/// Salle habituelle, via PUT /api/classes/{id}) et, séparément, permet
/// d'assigner un titulaire (professeur principal + matière, via
/// POST /api/affectations-enseignants) — deux opérations Api distinctes,
/// envoyées l'une après l'autre à l'enregistrement si un professeur ET une
/// matière sont sélectionnés.
///
/// N'assigne un nouveau titulaire QUE si la sélection diffère de l'actuelle
/// (ClasseCarte.TitulaireEnseignantId/TitulaireMatiereId) : resoumettre la
/// même affectation créerait un doublon, puisqu'aucun endpoint de
/// modification/suppression d'affectation n'existe. Limite connue : changer
/// de titulaire crée une nouvelle affectation sans désactiver l'ancienne (pas
/// de commande pour ça côté Api) — au prochain chargement,
/// ClassesListeViewModel retient arbitrairement la première affectation
/// ProfesseurPrincipal=true trouvée pour la classe.
///
/// Niveau de classe, année scolaire, type d'enseignement et filière ne sont
/// PAS éditables ici : attributs structurels, pas descriptifs — même
/// distinction que Classe.Modifier côté domaine.
/// </summary>
public sealed partial class ModifierClasseViewModel : ModalViewModelBase<bool>
{
    private readonly ClasseCarte _classe;
    private readonly IClasseRepository _serviceClasses;
    private readonly IAffectationEnseignantRepository _serviceAffectations;

    public IReadOnlyList<EnseignantApiDto> EnseignantsDisponibles { get; }
    public IReadOnlyList<MatiereApiDto> MatieresDisponibles { get; }

    [ObservableProperty]
    public partial string Nom { get; set; }

    [ObservableProperty]
    public partial string? NomErreur { get; set; }

    /// <summary>Index sélectionné du ComboBox Cycle — même correspondance
    /// directe à CycleApi que ClassesNouveauViewModel.CycleIndex.</summary>
    [ObservableProperty]
    public partial int CycleIndex { get; set; }

    [ObservableProperty]
    public partial decimal? EffectifMaximum { get; set; }

    [ObservableProperty]
    public partial string? EffectifMaximumErreur { get; set; }

    [ObservableProperty]
    public partial string SalleHabituelle { get; set; }

    [ObservableProperty]
    public partial EnseignantApiDto? ProfPrincipalSelectionne { get; set; }

    [ObservableProperty]
    public partial MatiereApiDto? MatiereSelectionnee { get; set; }

    /// <summary>Calculée uniquement au submit (voir EnregistrerAsync) :
    /// obligatoire seulement si un professeur principal est sélectionné,
    /// jamais sinon.</summary>
    [ObservableProperty]
    public partial string? MatiereErreur { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public ModifierClasseViewModel(
        ClasseCarte classe,
        IReadOnlyList<EnseignantApiDto> enseignantsDisponibles,
        IReadOnlyList<MatiereApiDto> matieresDisponibles,
        IClasseRepository serviceClasses,
        IAffectationEnseignantRepository serviceAffectations)
    {
        _classe = classe;
        _serviceClasses = serviceClasses;
        _serviceAffectations = serviceAffectations;

        EnseignantsDisponibles = enseignantsDisponibles.Where(e => e.Actif).ToList();
        MatieresDisponibles = matieresDisponibles;

        Nom = classe.Nom;
        CycleIndex = (int)classe.Cycle;
        EffectifMaximum = classe.Capacite;
        SalleHabituelle = classe.Salle ?? string.Empty;
        ProfPrincipalSelectionne = classe.TitulaireEnseignantId is { } idEnseignant
            ? EnseignantsDisponibles.FirstOrDefault(e => e.Id == idEnseignant)
            : null;
        MatiereSelectionnee = classe.TitulaireMatiereId is { } idMatiere
            ? MatieresDisponibles.FirstOrDefault(m => m.Id == idMatiere)
            : null;
    }

    [RelayCommand]
    private async Task EnregistrerAsync()
    {
        NomErreur = string.IsNullOrWhiteSpace(Nom) ? "Le nom de la classe est obligatoire." : null;
        EffectifMaximumErreur = EffectifMaximum is null ? "L'effectif maximum est obligatoire." : null;
        MatiereErreur = ProfPrincipalSelectionne is not null && MatiereSelectionnee is null
            ? "La matière est obligatoire pour assigner un titulaire."
            : null;

        if (NomErreur is not null || EffectifMaximumErreur is not null || MatiereErreur is not null)
        {
            return;
        }

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _serviceClasses.ModifierClasseAsync(
                _classe.Id,
                new ModifierClasseApiRequest(Nom, (CycleApi)CycleIndex, (int)EffectifMaximum!.Value,
                    string.IsNullOrWhiteSpace(SalleHabituelle) ? null : SalleHabituelle),
                CancellationToken.None);

            if (ProfPrincipalSelectionne is not null && MatiereSelectionnee is not null
                && (ProfPrincipalSelectionne.Id != _classe.TitulaireEnseignantId || MatiereSelectionnee.Id != _classe.TitulaireMatiereId))
            {
                await _serviceAffectations.CreerAffectationEnseignantAsync(
                    new CreerAffectationEnseignantApiRequest(
                        ProfPrincipalSelectionne.Id, _classe.Id, MatiereSelectionnee.Id, _classe.AnneeScolaireId,
                        Coefficient: null, HeuresParSemaine: null, ProfesseurPrincipal: true),
                    CancellationToken.None);
            }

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
