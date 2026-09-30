using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Stages;

/// <summary>Filtre segmenté du tableau — dérivé, comme StageLigne.Statut :
/// "TerminesSansNote" plutôt que "Terminés" tout court, pour que ce segment
/// serve son vrai but (repérer d'un coup d'œil les stages qu'il reste à
/// noter, pas simplement "dans le passé").</summary>
public enum FiltreStatutStage
{
    Tous,
    AVenir,
    EnCours,
    TerminesSansNote,
    Evalues,
}

/// <summary>
/// Alimente StagesListeView : le module Gestion des stages (2026-09-21,
/// recommandation UX/UI validée), réservé aux élèves d'une classe de
/// filière professionnelle (Classe.TypeEnseignement == Professionnel).
/// Même patron liste + volet de consultation que ElevesListeViewModel
/// (LigneConsultee lié en TwoWay à ListBox.SelectedItem).
/// </summary>
public sealed partial class StagesListeViewModel : ViewModelBase
{
    private readonly IStageRepository _serviceStages;
    private readonly IEleveRepository _serviceEleves;
    private readonly IClasseRepository _serviceClasses;
    private readonly IEnseignantRepository _serviceEnseignants;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IAnneeScolaireRepository _serviceAnnees;

    private IReadOnlyList<StageApiDto> _tousLesStages = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(AErreur))]
    public partial string? ErreurChargement { get; set; }

    public bool EstPret => !EstChargement && ErreurChargement is null;
    public bool AErreur => ErreurChargement is not null;

    public ObservableCollection<StageLigne> LignesAffichees { get; } = [];

    private IReadOnlyList<StageLigne> _toutesLesLignes = [];

    [ObservableProperty]
    public partial FiltreStatutStage FiltreStatut { get; set; } = FiltreStatutStage.Tous;

    [ObservableProperty]
    public partial StageLigne? LigneConsultee { get; set; }

    public string TexteEnTete => _toutesLesLignes.Count switch
    {
        0 => "Aucun stage enregistré",
        1 => "1 stage enregistré",
        _ => $"{_toutesLesLignes.Count} stages enregistrés",
    };

    public StagesListeViewModel() : this(
        ConteneurApplication.Fournisseur.GetRequiredService<IStageRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IEnseignantRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>())
    {
    }

    public StagesListeViewModel(
        IStageRepository serviceStages, IEleveRepository serviceEleves, IClasseRepository serviceClasses,
        IEnseignantRepository serviceEnseignants, IInscriptionRepository serviceInscriptions, IAnneeScolaireRepository serviceAnnees)
    {
        _serviceStages = serviceStages;
        _serviceEleves = serviceEleves;
        _serviceClasses = serviceClasses;
        _serviceEnseignants = serviceEnseignants;
        _serviceInscriptions = serviceInscriptions;
        _serviceAnnees = serviceAnnees;

        _ = ChargerAsync();
    }

    private async Task ChargerAsync()
    {
        EstChargement = true;
        ErreurChargement = null;
        LigneConsultee = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Vous devez être connecté pour consulter les stages.";
            EstChargement = false;
            return;
        }

        try
        {
            var ct = CancellationToken.None;
            var tacheStages = _serviceStages.ObtenirStagesAsync(null, null, null, ct);
            var tacheEleves = _serviceEleves.ObtenirElevesAsync(ct);
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            var tacheEnseignants = _serviceEnseignants.ObtenirEnseignantsAsync(ct);
            await Task.WhenAll(tacheStages, tacheEleves, tacheClasses, tacheEnseignants);

            _tousLesStages = tacheStages.Result;
            var nomsEleves = tacheEleves.Result.ToDictionary(e => e.Id, e => $"{e.Prenom} {e.Nom}");
            var nomsClasses = tacheClasses.Result.ToDictionary(c => c.Id, c => c.Nom);
            var nomsEnseignants = tacheEnseignants.Result.ToDictionary(e => e.Id, e => $"{e.Prenom} {e.Nom}");

            _toutesLesLignes = _tousLesStages
                .Select(s => new StageLigne(
                    s.Id, s.EleveId, s.ClasseId, s.AnneeScolaireId, s.EnseignantTuteurId,
                    nomsEleves.GetValueOrDefault(s.EleveId, "—"), nomsClasses.GetValueOrDefault(s.ClasseId, "—"),
                    nomsEnseignants.GetValueOrDefault(s.EnseignantTuteurId, "—"),
                    s.NomEntreprise, s.AdresseEntreprise, s.ThemeStage,
                    s.NomMaitreStage, s.TelephoneMaitreStage, s.EmailMaitreStage,
                    s.DateDebut, s.DateFin, s.NoteFinale, s.NoteSur, s.Appreciation))
                .OrderByDescending(l => l.DateDebut)
                .ToList();

            AppliquerFiltre();
            OnPropertyChanged(nameof(TexteEnTete));
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurChargement = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurChargement = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstChargement = false;
        }
    }

    partial void OnFiltreStatutChanged(FiltreStatutStage value) => AppliquerFiltre();

    private void AppliquerFiltre()
    {
        var visibles = FiltreStatut switch
        {
            FiltreStatutStage.AVenir => _toutesLesLignes.Where(l => l.Statut == StatutStage.AVenir),
            FiltreStatutStage.EnCours => _toutesLesLignes.Where(l => l.Statut == StatutStage.EnCours),
            FiltreStatutStage.TerminesSansNote => _toutesLesLignes.Where(l => l.Statut == StatutStage.TermineSansNote),
            FiltreStatutStage.Evalues => _toutesLesLignes.Where(l => l.Statut == StatutStage.Evalue),
            _ => _toutesLesLignes,
        };

        var idConsultee = LigneConsultee?.Id;
        LignesAffichees.Clear();
        foreach (var ligne in visibles) LignesAffichees.Add(ligne);
        LigneConsultee = idConsultee is { } id ? LignesAffichees.FirstOrDefault(l => l.Id == id) : null;
    }

    [RelayCommand]
    private void FermerConsultation() => LigneConsultee = null;

    [RelayCommand]
    private async Task NouveauStageAsync()
    {
        var vm = new StageViewModel(_serviceEleves, _serviceClasses, _serviceEnseignants, _serviceInscriptions, _serviceAnnees, _serviceStages);
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        if (enregistre == true) await ChargerAsync();
    }

    [RelayCommand]
    private async Task ModifierAsync(StageLigne ligne)
    {
        var stage = _tousLesStages.FirstOrDefault(s => s.Id == ligne.Id);
        if (stage is null) return;

        var vm = new StageViewModel(
            _serviceEleves, _serviceClasses, _serviceEnseignants, _serviceInscriptions, _serviceAnnees, _serviceStages,
            stage, ligne.EleveNom, ligne.ClasseNom);
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        if (enregistre == true) await ChargerAsync();
    }

    [RelayCommand]
    private async Task ArchiverAsync(StageLigne ligne)
    {
        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            "Archiver ce stage ?",
            $"Le stage de {ligne.EleveNom} chez {ligne.NomEntreprise} sera archivé et retiré de la liste.",
            ct => _serviceStages.ArchiverStageAsync(ligne.Id, ct),
            texteConfirmer: "Archiver",
            destructif: true);

        if (confirme) await ChargerAsync();
    }
}
