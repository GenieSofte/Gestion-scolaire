using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Classes;

/// <summary>
/// Alimente ClassesNouveauView, appelant réellement POST /api/classes —
/// fusion du câblage Api de l'ami avec la fidélité de transcription
/// d'origine (classes-nouveau.html, 248 lignes).
///
/// Ce que l'Api ajoute de réel par rapport à la maquette d'origine : Niveau
/// de classe, Année scolaire et Type d'enseignement, TROIS champs absents de
/// la maquette mais exigés par POST /api/classes (CreerClasseValidator),
/// sans lesquels la création est structurellement impossible. Les deux
/// premiers sont chargés depuis l'Api (GET /api/niveaux-classes,
/// GET /api/annees-scolaires), le troisième reste un simple choix
/// Général/Professionnel (2 valeurs fixes, aucun endpoint nécessaire).
///
/// - SalleHabituelle (2026-09-20) : DEVENUE réelle — Classe porte désormais
///   un champ Salle (voir le commentaire de tête de ClasseCarte, qui
///   documentait son absence avant ce jour), donc envoyée pour de vrai dans
///   CreerClasseApiRequest.
/// - ProfPrincipal (professeur principal) : reste NON envoyé à la création,
///   à dessein — assigner un titulaire suppose aussi une matière (
///   AffectationEnseignant l'exige), qu'un simple ComboBox "Professeur
///   principal" seul ne capture pas ; plutôt que d'ajouter un second champ
///   Matière ici pour une simple nouvelle classe (qui n'a évidemment encore
///   aucun cours), cette affectation se fait désormais depuis la modale
///   "Modifier une classe" (Modals/ModifierClasseViewModel), qui demande
///   les deux. Conservé visible et sélectionnable ici (fidélité de l'écran),
///   avec un texte d'aide qui le dit explicitement.
/// </summary>
public partial class ClassesNouveauViewModel : ViewModelBase
{
    private readonly IClasseRepository _serviceClasses;
    private readonly INiveauClasseRepository _serviceNiveauxClasses;
    private readonly IAnneeScolaireRepository _serviceAnneesScolaires;
    private readonly IEnseignantRepository _serviceEnseignants;

    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } =
    [
        new("Classes", false),
        new("Nouvelle classe", true),
    ];

    public ObservableCollection<NiveauClasseApiDto> NiveauxDisponibles { get; } = [];
    public ObservableCollection<AnneeScolaireApiDto> AnneesDisponibles { get; } = [];

    /// <summary>Enseignants actifs, pour le ComboBox "Professeur principal"
    /// (chargé mais non envoyé, voir le commentaire de tête).</summary>
    public ObservableCollection<EnseignantApiDto> EnseignantsDisponibles { get; } = [];

    [ObservableProperty]
    public partial bool EstChargementReferences { get; set; } = true;

    [ObservableProperty]
    public partial bool EstEnvoiEnCours { get; set; }

    // ---------- Identité de la classe (classes-nouveau.html:93-145) ----------

    [ObservableProperty]
    public partial string Nom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NomErreur { get; set; }

    /// <summary>Index sélectionné du ComboBox Cycle (-1=aucune sélection).
    /// L'ordre des 3 ComboBoxItem (Primaire/Collège/Lycée) correspond
    /// exactement à celui de CycleApi : l'index se caste donc directement,
    /// sans table de correspondance.</summary>
    [ObservableProperty]
    public partial int CycleIndex { get; set; } = -1;

    [ObservableProperty]
    public partial string? CycleErreur { get; set; }

    [ObservableProperty]
    public partial NiveauClasseApiDto? NiveauSelectionne { get; set; }

    [ObservableProperty]
    public partial string? NiveauErreur { get; set; }

    [ObservableProperty]
    public partial AnneeScolaireApiDto? AnneeSelectionnee { get; set; }

    [ObservableProperty]
    public partial string? AnneeErreur { get; set; }

    /// <summary>Index du ComboBox Type d'enseignement (0=Général,
    /// 1=Professionnel — même correspondance directe que CycleIndex).</summary>
    [ObservableProperty]
    public partial int TypeEnseignementIndex { get; set; }

    /// <summary>Professeur principal (classes-nouveau.html:114-135).
    /// Facultatif : aucune erreur n'est jamais calculée sur ce champ.
    /// Réellement chargé depuis GET /api/enseignants, mais NON envoyé au
    /// submit — voir le commentaire de tête.</summary>
    [ObservableProperty]
    public partial EnseignantApiDto? ProfPrincipalSelectionne { get; set; }

    /// <summary>Salle habituelle (classes-nouveau.html:146-148). Facultative,
    /// envoyée pour de vrai depuis le 2026-09-20 — voir le commentaire de tête.</summary>
    [ObservableProperty]
    public partial string SalleHabituelle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial decimal? EffectifMaximum { get; set; }

    [ObservableProperty]
    public partial string? EffectifMaximumErreur { get; set; }

    // ---------- Barre d'action ----------

    [ObservableProperty]
    public partial string StatutFormulaire { get; set; } = "Aucune modification enregistrée";

    // ---------- markDirty (classes-nouveau.html:215-217) ----------

    partial void OnNomChanged(string value) => MarquerModifie();
    partial void OnCycleIndexChanged(int value) => MarquerModifie();
    partial void OnNiveauSelectionneChanged(NiveauClasseApiDto? value) => MarquerModifie();
    partial void OnAnneeSelectionneeChanged(AnneeScolaireApiDto? value) => MarquerModifie();
    partial void OnTypeEnseignementIndexChanged(int value) => MarquerModifie();
    partial void OnProfPrincipalSelectionneChanged(EnseignantApiDto? value) => MarquerModifie();
    partial void OnSalleHabituelleChanged(string value) => MarquerModifie();
    partial void OnEffectifMaximumChanged(decimal? value) => MarquerModifie();

    private void MarquerModifie() => StatutFormulaire = "Modifications non enregistrées";

    public ClassesNouveauViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<INiveauClasseRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IEnseignantRepository>())
    {
    }

    public ClassesNouveauViewModel(
        IClasseRepository serviceClasses,
        INiveauClasseRepository serviceNiveauxClasses,
        IAnneeScolaireRepository serviceAnneesScolaires,
        IEnseignantRepository serviceEnseignants)
    {
        _serviceClasses = serviceClasses;
        _serviceNiveauxClasses = serviceNiveauxClasses;
        _serviceAnneesScolaires = serviceAnneesScolaires;
        _serviceEnseignants = serviceEnseignants;
        _ = ChargerReferencesAsync();
    }

    private async Task ChargerReferencesAsync()
    {
        EstChargementReferences = true;

        if (!SessionUtilisateur.EstConnecte)
        {
            StatutFormulaire = "Vous devez être connecté pour créer une classe.";
            EstChargementReferences = false;
            return;
        }

        try
        {
            var niveaux = await _serviceNiveauxClasses.ObtenirNiveauxClassesAsync(CancellationToken.None);
            NiveauxDisponibles.Clear();
            foreach (var niveau in niveaux) NiveauxDisponibles.Add(niveau);

            var annees = await _serviceAnneesScolaires.ObtenirAnneesScolairesAsync(CancellationToken.None);
            AnneesDisponibles.Clear();
            foreach (var annee in annees) AnneesDisponibles.Add(annee);

            // Seuls les enseignants actifs ont vocation à être proposés
            // comme professeur principal d'une nouvelle classe.
            var enseignants = await _serviceEnseignants.ObtenirEnseignantsAsync(CancellationToken.None);
            EnseignantsDisponibles.Clear();
            foreach (var enseignant in enseignants.Where(e => e.Actif)) EnseignantsDisponibles.Add(enseignant);
        }
        catch (AppelApiEchoueException ex)
        {
            StatutFormulaire = $"Impossible de charger les données de référence : {ex.Message}";
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            StatutFormulaire = $"Impossible de charger les données de référence : {TraducteurErreurs.VersMessageHumain(ex)}";
        }
        finally
        {
            EstChargementReferences = false;
        }
    }

    /// <summary>
    /// classes-nouveau.html:226-244 (submit du formulaire) : vide toutes les
    /// erreurs, les recalcule champ par champ, puis appelle réellement
    /// POST /api/classes si tout est valide. SalleHabituelle part réellement
    /// dans la requête ; ProfPrincipalSelectionne reste saisissable pour la
    /// fidélité de l'écran mais n'est jamais envoyé (voir le commentaire de
    /// tête). Aucun des deux ne bloque jamais la soumission.
    /// </summary>
    [RelayCommand]
    private async Task Creer()
    {
        NomErreur = string.IsNullOrWhiteSpace(Nom) ? "Le nom de la classe est obligatoire." : null;
        CycleErreur = CycleIndex < 0 ? "Le cycle est obligatoire." : null;
        NiveauErreur = NiveauSelectionne is null ? "Le niveau de classe est obligatoire." : null;
        AnneeErreur = AnneeSelectionnee is null ? "L'année scolaire est obligatoire." : null;
        EffectifMaximumErreur = EffectifMaximum is null ? "L'effectif maximum est obligatoire." : null;

        if (NomErreur is not null || CycleErreur is not null || NiveauErreur is not null
            || AnneeErreur is not null || EffectifMaximumErreur is not null)
        {
            StatutFormulaire = "Corrigez les champs en rouge avant d’enregistrer";
            return;
        }

        EstEnvoiEnCours = true;
        StatutFormulaire = "Enregistrement…";
        try
        {
            var requete = new CreerClasseApiRequest(
                Nom,
                NiveauSelectionne!.Id,
                AnneeSelectionnee!.Id,
                (CycleApi)CycleIndex,
                (TypeEnseignementApi)TypeEnseignementIndex,
                FiliereId: null,
                Capacite: (int)EffectifMaximum!.Value,
                Salle: string.IsNullOrWhiteSpace(SalleHabituelle) ? null : SalleHabituelle);
            await _serviceClasses.CreerClasseAsync(requete, CancellationToken.None);

            Nom = string.Empty;
            CycleIndex = -1;
            NiveauSelectionne = null;
            AnneeSelectionnee = null;
            TypeEnseignementIndex = 0;
            ProfPrincipalSelectionne = null;
            SalleHabituelle = string.Empty;
            EffectifMaximum = null;
            StatutFormulaire = "Classe créée avec succès.";
        }
        catch (AppelApiEchoueException ex)
        {
            StatutFormulaire = ex.Message;
        }
        catch (DomainException ex)
        {
            StatutFormulaire = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            StatutFormulaire = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnvoiEnCours = false;
        }
    }
}
