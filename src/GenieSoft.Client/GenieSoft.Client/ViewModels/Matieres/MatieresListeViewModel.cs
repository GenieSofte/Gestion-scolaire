using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;

using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Matieres;

/// <summary>
/// Alimente MatieresListeView avec les matières réelles de l'établissement du
/// poste (GET /api/matieres). Retravaillée le 2026-09-20 (recommandation
/// UX/UI validée, même chantier qu'Enseignants) :
///
/// - Recherche (Nom/Code) réellement câblée — contrairement à Enseignants/
///   Élèves, où elle reste décorative faute d'endpoint dédié : ici le filtre
///   est purement client sur des données déjà chargées, aucun endpoint
///   n'est nécessaire.
/// - Tri réel sur la colonne "Matière" (bascule ascendant/descendant).
/// - Le chip "Cycle : Collège" et le bouton "Filtrer" de la maquette sont
///   retirés : les colonnes Cycle/Coefficient ne sont plus des valeurs
///   figées à filtrer, mais des résumés calculés (voir MatiereLigne) —
///   un filtre statique sur une valeur qui n'existe plus telle quelle
///   n'aurait aucun sens.
/// - Clic sur une ligne -> modale d'aperçu autonome (MatiereApercuViewModel),
///   même patron que EnseignantsListeViewModel/ClassesListeViewModel.
/// - Menu "…" de chaque ligne : "Voir la fiche" (navigation réelle),
///   "Modifier" (modale réelle, PUT /api/matieres/{id}), "Archiver" (réel,
///   DELETE /api/matieres/{id}, avec confirmation) — remplace "Voir les
///   enseignants" de la maquette, qui ne cible aucun écran séparé (cette
///   information vit déjà dans la fiche, carte "Enseignants assignés").
/// </summary>
public partial class MatieresListeViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IMatiereRepository _serviceMatieres;
    private readonly ICoefficientMatiereRepository _serviceCoefficients;
    private readonly INiveauClasseRepository _serviceNiveauxClasses;
    private readonly IAffectationEnseignantRepository _serviceAffectations;

    public ObservableCollection<MatiereLigne> Lignes { get; } = [];

    /// <summary>Sous-ensemble filtré (recherche) et trié de <see cref="Lignes"/>
    /// — c'est cette collection que l'ItemsSource de la ListBox lie.</summary>
    public ObservableCollection<MatiereLigne> LignesAffichees { get; } = [];

    [ObservableProperty]
    public partial string TermeRecherche { get; set; } = string.Empty;

    partial void OnTermeRechercheChanged(string value) => AppliquerFiltreEtTri();

    /// <summary>Tri sur la colonne "Matière" (matieres.html:108, th-sort) :
    /// vrai = ordre alphabétique croissant (état par défaut de la maquette,
    /// chevron-up), faux = décroissant.</summary>
    [ObservableProperty]
    public partial bool TriAscendant { get; set; } = true;

    [RelayCommand]
    private void BasculerTri()
    {
        TriAscendant = !TriAscendant;
        AppliquerFiltreEtTri();
    }

    private void AppliquerFiltreEtTri()
    {
        IEnumerable<MatiereLigne> visibles = string.IsNullOrWhiteSpace(TermeRecherche)
            ? Lignes
            : Lignes.Where(l =>
                l.Nom.Contains(TermeRecherche, StringComparison.OrdinalIgnoreCase) ||
                (l.Code?.Contains(TermeRecherche, StringComparison.OrdinalIgnoreCase) ?? false));

        visibles = TriAscendant
            ? visibles.OrderBy(l => l.Nom, StringComparer.OrdinalIgnoreCase)
            : visibles.OrderByDescending(l => l.Nom, StringComparer.OrdinalIgnoreCase);

        LignesAffichees.Clear();
        foreach (var ligne in visibles) LignesAffichees.Add(ligne);
    }

    /// <summary>Ligne sélectionnée dans la ListBox : sélectionner une ligne
    /// ouvre la modale d'aperçu autonome, remise à null une fois refermée
    /// pour qu'une resélection de la même ligne rouvre bien la modale.</summary>
    [ObservableProperty]
    public partial MatiereLigne? LigneConsultee { get; set; }

    partial void OnLigneConsulteeChanged(MatiereLigne? value)
    {
        if (value is not null) _ = OuvrirApercuAsync(value);
    }

    private async Task OuvrirApercuAsync(MatiereLigne ligne)
    {
        var vm = new MatiereApercuViewModel(ligne);
        var ouvrirFiche = await ServiceModal.Instance.OuvrirAsync(vm);
        LigneConsultee = null;

        if (ouvrirFiche == true)
        {
            VoirFiche(ligne);
        }
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(AErreur))]
    public partial string? ErreurChargement { get; set; }

    public bool EstPret => !EstChargement && ErreurChargement is null;
    public bool AErreur => ErreurChargement is not null;

    [ObservableProperty]
    public partial string TexteEnTete { get; set; } = "Chargement…";

    [ObservableProperty]
    public partial string TexteToolbar { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TexteTotal { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BarreSelectionVisible))]
    [NotifyPropertyChangedFor(nameof(TexteSelection))]
    public partial int NombreSelectionnes { get; set; }

    public bool BarreSelectionVisible => NombreSelectionnes > 0;

    public string TexteSelection => $"{NombreSelectionnes} matière(s) sélectionnée(s)";

    public bool ToutSelectionne
    {
        get => Lignes.Count > 0 && Lignes.All(l => l.EstSelectionne);
        set
        {
            foreach (var ligne in Lignes) ligne.EstSelectionne = value;
        }
    }

    /// <summary>ServiceCoefficientsMatiere/ServiceAffectationsEnseignants restent en
    /// ligne (HTTP) : pas encore d'équivalent SQLite local pour ces deux domaines
    /// — écart connu (voir la même remarque sur FinancesViewModel).</summary>
    public MatieresListeViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IMatiereRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<ICoefficientMatiereRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<INiveauClasseRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IAffectationEnseignantRepository>())
    {
    }

    public MatieresListeViewModel(
        IMatiereRepository serviceMatieres, ICoefficientMatiereRepository serviceCoefficients,
        INiveauClasseRepository serviceNiveauxClasses, IAffectationEnseignantRepository serviceAffectations)
    {
        _serviceMatieres = serviceMatieres;
        _serviceCoefficients = serviceCoefficients;
        _serviceNiveauxClasses = serviceNiveauxClasses;
        _serviceAffectations = serviceAffectations;
        _ = ChargerMatieresAsync();
    }

    private async Task ChargerMatieresAsync()
    {
        EstChargement = true;
        ErreurChargement = null;
        LigneConsultee = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Vous devez être connecté pour consulter la liste des matières.";
            EstChargement = false;
            return;
        }

        try
        {
            var ct = CancellationToken.None;
            var tacheMatieres = _serviceMatieres.ObtenirMatieresAsync(ct);
            var tacheCoefficients = _serviceCoefficients.ObtenirCoefficientsAsync(ct);
            var tacheNiveaux = _serviceNiveauxClasses.ObtenirNiveauxClassesAsync(ct);
            var tacheAffectations = _serviceAffectations.ObtenirAffectationsEnseignantsAsync(ct);
            await Task.WhenAll(tacheMatieres, tacheCoefficients, tacheNiveaux, tacheAffectations);

            var cycleParNiveau = tacheNiveaux.Result.ToDictionary(n => n.Id, n => n.Cycle);

            Lignes.Clear();
            foreach (var matiere in tacheMatieres.Result)
            {
                var coefficientsMatiere = tacheCoefficients.Result.Where(c => c.MatiereId == matiere.Id).ToList();
                var affectationsMatiere = tacheAffectations.Result.Where(a => a.MatiereId == matiere.Id).ToList();

                var ligne = new MatiereLigne(
                    matiere.Id, matiere.Nom, matiere.Code,
                    CalculsMatiere.CalculerCyclesAffiche(coefficientsMatiere, cycleParNiveau),
                    CalculsMatiere.CalculerCoefficientAffiche(coefficientsMatiere),
                    affectationsMatiere.Select(a => a.EnseignantId).Distinct().Count(),
                    affectationsMatiere.Select(a => a.ClasseId).Distinct().Count());

                ligne.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(MatiereLigne.EstSelectionne)) RecalculerSelection();
                };
                Lignes.Add(ligne);
            }

            TexteEnTete = tacheMatieres.Result.Count switch
            {
                0 => "Aucune matière",
                1 => "1 matière",
                _ => $"{tacheMatieres.Result.Count} matières",
            };
            TexteToolbar = $"{tacheMatieres.Result.Count} sur {tacheMatieres.Result.Count}";
            TexteTotal = tacheMatieres.Result.Count switch
            {
                0 => "Aucune matière au total",
                1 => "1 matière au total",
                _ => $"{tacheMatieres.Result.Count} matières au total",
            };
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
            OnPropertyChanged(nameof(ToutSelectionne));
            AppliquerFiltreEtTri();
        }
    }

    private void RecalculerSelection()
    {
        NombreSelectionnes = Lignes.Count(l => l.EstSelectionne);
        OnPropertyChanged(nameof(ToutSelectionne));
    }

    [RelayCommand]
    private void AnnulerSelection()
    {
        foreach (var ligne in Lignes) ligne.EstSelectionne = false;
    }

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    [RelayCommand]
    private void NaviguerVersNouvelleMatiere() => NavigationDemandee?.Invoke(this, "matieres-nouveau");

    /// <summary>"Voir la fiche" (menu "…" de chaque ligne, et bouton "Ouvrir
    /// la fiche complète" de la modale d'aperçu) : navigation réelle vers la
    /// fiche complète de la matière.</summary>
    [RelayCommand]
    private void VoirFiche(MatiereLigne ligne)
    {
        ContexteFicheMatiere.Prochain = ligne;
        NavigationDemandee?.Invoke(this, "matieres-fiche");
    }

    /// <summary>"Modifier" (menu "…" de chaque ligne) : ouvre la modale
    /// "Modifier la matière" et recharge la liste si elle a été enregistrée.</summary>
    [RelayCommand]
    private async Task ModifierMatiereAsync(MatiereLigne ligne)
    {
        var vm = new ModifierMatiereViewModel(ligne, _serviceMatieres);
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        if (enregistre == true)
        {
            await ChargerMatieresAsync();
        }
    }

    /// <summary>"Archiver" (menu "…" de chaque ligne) : supprime logiquement
    /// la matière (DELETE /api/matieres/{id}), avec confirmation.</summary>
    [RelayCommand]
    private async Task ArchiverAsync(MatiereLigne ligne)
    {
        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            "Archiver cette matière ?",
            $"{ligne.Nom} sera archivée et ne sera plus visible dans la liste des matières.",
            ct => _serviceMatieres.ArchiverMatiereAsync(ligne.Id, ct),
            texteConfirmer: "Archiver",
            destructif: true);

        if (confirme)
        {
            await ChargerMatieresAsync();
        }
    }
}
