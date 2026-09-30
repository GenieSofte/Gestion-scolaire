using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Stages;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>
/// Modale de création/modification d'un stage (module Gestion des stages,
/// 2026-09-21, recommandation UX/UI validée). L'élève n'est sélectionnable
/// qu'à la création, parmi les élèves ACTUELLEMENT inscrits dans une classe
/// de filière professionnelle (Classe.TypeEnseignement == Professionnel) —
/// la classe se déduit alors automatiquement de cette inscription, jamais
/// choisie indépendamment (une seule source de vérité). À la modification,
/// élève et classe restent affichés mais figés : Stage.Modifier() côté
/// domaine ne les prend pas en paramètre — attributs structurels, pas
/// descriptifs, même convention que CreneauEdtViewModel/ClasseId.
/// </summary>
public sealed partial class StageViewModel : ModalViewModelBase<bool>
{
    private readonly IStageRepository _serviceStages;
    private readonly IEleveRepository _serviceEleves;
    private readonly IClasseRepository _serviceClasses;
    private readonly IEnseignantRepository _serviceEnseignants;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IAnneeScolaireRepository _serviceAnnees;

    private readonly StageApiDto? _stageAModifier;
    private IReadOnlyDictionary<Guid, (Guid ClasseId, string ClasseNom, Guid AnneeScolaireId)> _classeParEleve =
        new Dictionary<Guid, (Guid, string, Guid)>();

    public bool EstCreation { get; }
    public string Titre => EstCreation ? "Nouveau stage" : "Modifier le stage";

    /// <summary>Nom de l'élève affiché en lecture seule (les deux modes :
    /// pré-rempli après sélection à la création, transmis directement à la
    /// modification).</summary>
    [ObservableProperty]
    public partial string? EleveNomAffiche { get; set; }

    public string? ClasseNomAffiche { get; private set; }

    public ObservableCollection<OptionNommee> ElevesDisponibles { get; } = [];
    public ObservableCollection<OptionNommee> EnseignantsDisponibles { get; } = [];

    [ObservableProperty]
    public partial OptionNommee? EleveSelectionne { get; set; }

    [ObservableProperty]
    public partial OptionNommee? EnseignantTuteurSelectionne { get; set; }

    [ObservableProperty]
    public partial string? NomEntreprise { get; set; }

    [ObservableProperty]
    public partial string? AdresseEntreprise { get; set; }

    [ObservableProperty]
    public partial string? ThemeStage { get; set; }

    [ObservableProperty]
    public partial string? NomMaitreStage { get; set; }

    [ObservableProperty]
    public partial string? TelephoneMaitreStage { get; set; }

    [ObservableProperty]
    public partial string? EmailMaitreStage { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? DateDebut { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? DateFin { get; set; }

    [ObservableProperty]
    public partial string? NoteFinale { get; set; }

    public decimal NoteSur { get; private set; } = 20;

    [ObservableProperty]
    public partial string? Appreciation { get; set; }

    [ObservableProperty]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    /// <summary>Construit la modale en mode CRÉATION.</summary>
    public StageViewModel(
        IEleveRepository serviceEleves, IClasseRepository serviceClasses, IEnseignantRepository serviceEnseignants,
        IInscriptionRepository serviceInscriptions, IAnneeScolaireRepository serviceAnnees, IStageRepository serviceStages)
    {
        _serviceEleves = serviceEleves;
        _serviceClasses = serviceClasses;
        _serviceEnseignants = serviceEnseignants;
        _serviceInscriptions = serviceInscriptions;
        _serviceAnnees = serviceAnnees;
        _serviceStages = serviceStages;

        EstCreation = true;
        DateDebut = DateTimeOffset.Now;
        DateFin = DateTimeOffset.Now.AddDays(28);

        _ = ChargerAsync();
    }

    /// <summary>Construit la modale en mode MODIFICATION.</summary>
    public StageViewModel(
        IEleveRepository serviceEleves, IClasseRepository serviceClasses, IEnseignantRepository serviceEnseignants,
        IInscriptionRepository serviceInscriptions, IAnneeScolaireRepository serviceAnnees, IStageRepository serviceStages,
        StageApiDto stageAModifier, string eleveNomAffiche, string classeNomAffiche)
    {
        _serviceEleves = serviceEleves;
        _serviceClasses = serviceClasses;
        _serviceEnseignants = serviceEnseignants;
        _serviceInscriptions = serviceInscriptions;
        _serviceAnnees = serviceAnnees;
        _serviceStages = serviceStages;

        EstCreation = false;
        _stageAModifier = stageAModifier;
        EleveNomAffiche = eleveNomAffiche;
        ClasseNomAffiche = classeNomAffiche;

        NomEntreprise = stageAModifier.NomEntreprise;
        AdresseEntreprise = stageAModifier.AdresseEntreprise;
        ThemeStage = stageAModifier.ThemeStage;
        NomMaitreStage = stageAModifier.NomMaitreStage;
        TelephoneMaitreStage = stageAModifier.TelephoneMaitreStage;
        EmailMaitreStage = stageAModifier.EmailMaitreStage;
        DateDebut = stageAModifier.DateDebut;
        DateFin = stageAModifier.DateFin;
        NoteFinale = stageAModifier.NoteFinale?.ToString("0.##");
        NoteSur = stageAModifier.NoteSur;
        Appreciation = stageAModifier.Appreciation;

        _ = ChargerAsync();
    }

    private async Task ChargerAsync()
    {
        EstChargement = true;
        MessageErreur = null;

        try
        {
            var ct = CancellationToken.None;
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            var tacheEnseignants = _serviceEnseignants.ObtenirEnseignantsAsync(ct);
            await Task.WhenAll(tacheClasses, tacheEnseignants);

            EnseignantsDisponibles.Clear();
            foreach (var enseignant in tacheEnseignants.Result.Where(e => e.Actif).OrderBy(e => e.Nom))
                EnseignantsDisponibles.Add(new OptionNommee(enseignant.Id, $"{enseignant.Prenom} {enseignant.Nom}"));

            if (EstCreation)
            {
                var classesProfessionnelles = tacheClasses.Result
                    .Where(c => c.TypeEnseignement == TypeEnseignementApi.Professionnel)
                    .ToDictionary(c => c.Id, c => c);

                var tacheInscriptions = _serviceInscriptions.ObtenirInscriptionsAsync(ct);
                var tacheEleves = _serviceEleves.ObtenirElevesAsync(ct);
                var tacheAnnees = _serviceAnnees.ObtenirAnneesScolairesAsync(ct);
                await Task.WhenAll(tacheInscriptions, tacheEleves, tacheAnnees);

                var nomsEleves = tacheEleves.Result.ToDictionary(e => e.Id, e => $"{e.Prenom} {e.Nom}");

                _classeParEleve = tacheInscriptions.Result
                    .Where(i => classesProfessionnelles.ContainsKey(i.ClasseId))
                    .GroupBy(i => i.EleveId)
                    .ToDictionary(
                        g => g.Key,
                        g => (g.First().ClasseId, classesProfessionnelles[g.First().ClasseId].Nom, g.First().AnneeScolaireId));

                ElevesDisponibles.Clear();
                foreach (var eleveId in _classeParEleve.Keys.OrderBy(id => nomsEleves.GetValueOrDefault(id, "")))
                    ElevesDisponibles.Add(new OptionNommee(eleveId, nomsEleves.GetValueOrDefault(eleveId, "—")));
            }
            else if (_stageAModifier is not null)
            {
                EnseignantTuteurSelectionne = EnseignantsDisponibles.FirstOrDefault(o => o.Id == _stageAModifier.EnseignantTuteurId);
            }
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
            EstChargement = false;
        }
    }

    partial void OnEleveSelectionneChanged(OptionNommee? value)
    {
        if (value is not null && _classeParEleve.TryGetValue(value.Id, out var info))
        {
            EleveNomAffiche = value.Nom;
            ClasseNomAffiche = info.ClasseNom;
        }
        else
        {
            ClasseNomAffiche = null;
        }
        OnPropertyChanged(nameof(ClasseNomAffiche));
    }

    [RelayCommand]
    private async Task EnregistrerAsync()
    {
        MessageErreur = null;

        if (EstCreation && EleveSelectionne is null)
        {
            MessageErreur = "Sélectionnez un élève de filière professionnelle.";
            return;
        }
        if (EnseignantTuteurSelectionne is null || string.IsNullOrWhiteSpace(NomEntreprise) ||
            string.IsNullOrWhiteSpace(ThemeStage) || string.IsNullOrWhiteSpace(NomMaitreStage))
        {
            MessageErreur = "Renseignez l'entreprise, le thème, le tuteur pédagogique et le maître de stage.";
            return;
        }
        if (DateDebut is null || DateFin is null || DateFin <= DateDebut)
        {
            MessageErreur = "La date de fin doit être postérieure à la date de début.";
            return;
        }

        decimal? noteFinale = null;
        if (!string.IsNullOrWhiteSpace(NoteFinale))
        {
            // Accepte la virgule (saisie naturelle en français, CurrentCulture)
            // ET le point (InvariantCulture) : un champ numérique ne doit pas
            // dépendre en silence de la culture du poste pour rester utilisable.
            if (!decimal.TryParse(NoteFinale, NumberStyles.Number, CultureInfo.CurrentCulture, out var valeurNote) &&
                !decimal.TryParse(NoteFinale, NumberStyles.Number, CultureInfo.InvariantCulture, out valeurNote))
            {
                MessageErreur = "La note doit être un nombre.";
                return;
            }
            noteFinale = valeurNote;
        }

        EstEnCours = true;
        try
        {
            var ct = CancellationToken.None;

            if (EstCreation)
            {
                if (!_classeParEleve.TryGetValue(EleveSelectionne!.Id, out var info))
                {
                    MessageErreur = "Cet élève n'a plus d'inscription dans une classe professionnelle.";
                    return;
                }

                await _serviceStages.CreerStageAsync(new CreerStageApiRequest(
                    EleveSelectionne.Id, info.ClasseId, info.AnneeScolaireId, NomEntreprise!, AdresseEntreprise, ThemeStage!,
                    EnseignantTuteurSelectionne.Id, NomMaitreStage!, TelephoneMaitreStage, EmailMaitreStage,
                    DateDebut!.Value.UtcDateTime, DateFin!.Value.UtcDateTime), ct);
            }
            else
            {
                await _serviceStages.ModifierStageAsync(_stageAModifier!.Id, new ModifierStageApiRequest(
                    NomEntreprise!, AdresseEntreprise, ThemeStage!, EnseignantTuteurSelectionne.Id,
                    NomMaitreStage!, TelephoneMaitreStage, EmailMaitreStage,
                    DateDebut!.Value.UtcDateTime, DateFin!.Value.UtcDateTime, noteFinale, Appreciation), ct);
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
    private void Annuler() => Fermer(false);
}
