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
/// Revue d'équipe du 2026-10-04 (RAPPORT.md §44, même rigueur que §41/§39.13
/// sur Enseignants/Élèves) qui corrige les lacunes constatées :
/// - "Annuler" et le fil d'Ariane "Classes" étaient tous deux totalement
///   inertes — aucune commande, aucune implémentation d'IDemandeNavigation.
///   Les deux naviguent désormais réellement vers la liste.
/// - Validation vivante sur tous les champs (recalculée à chaque frappe, pas
///   seulement au clic sur "Créer la classe"), bornes alignées sur
///   CreerClasseValidator (serveur) : Nom/Salle ≤100.
/// - "Effectif maximum" (<see cref="EffectifMaximum"/>) : arrondi à l'entier
///   dès la saisie (évite une troncature silencieuse au submit), borné à
///   [1, 500] — le serveur n'impose qu'un minimum, 500 est une borne haute
///   raisonnable décidée par l'équipe (aucune classe physique ne la dépasse).
/// - "Professeur principal" devient réellement assignable à la création :
///   un champ "Matière" est ajouté à côté (nécessaire pour créer
///   l'affectation, AffectationEnseignant l'exige), et l'affectation de
///   titulaire est créée pour de vrai (POST /api/affectations-enseignants)
///   juste après la classe si les deux sont renseignés — supprime le
///   détour obligatoire par "Modifier" juste après la création. Avant cette
///   revue, la sélection était chargée et affichée mais toujours jetée,
///   signalée seulement par un texte d'aide.
/// - Message d'échec contextualisé : "Impossible de créer la classe :
///   {raison}" au lieu du texte brut de l'exception seul.
/// - Message de succès personnalisé, nommant la classe créée.
///
/// Point 7.2 de l'audit (2026-10-20) : la paire ProfPrincipalSelectionne/MatiereSelectionnee
/// ci-dessus ne permettait de saisir qu'UNE seule matière à la création, alors qu'une classe en
/// enseigne normalement plusieurs — remplacée par <see cref="MatieresChoix"/>, une ligne par
/// matière de l'établissement (case à cocher + enseignant), chacune pouvant devenir la ligne
/// "titulaire" (recommandation explicite de l'audit : le professeur principal devient un
/// drapeau sur une des affectations choisies, plutôt qu'un champ séparé). Une AffectationEnseignant
/// est créée par ligne cochée, exactement comme l'ancien mécanisme en créait une seule.
/// </summary>
public partial class ClassesNouveauViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IClasseRepository _serviceClasses;
    private readonly INiveauClasseRepository _serviceNiveauxClasses;
    private readonly IAnneeScolaireRepository _serviceAnneesScolaires;
    private readonly IEnseignantRepository _serviceEnseignants;
    private readonly IMatiereRepository _serviceMatieres;
    private readonly IAffectationEnseignantRepository _serviceAffectations;

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } =
    [
        new("Classes", false),
        new("Nouvelle classe", true),
    ];

    public ObservableCollection<NiveauClasseApiDto> NiveauxDisponibles { get; } = [];
    public ObservableCollection<AnneeScolaireApiDto> AnneesDisponibles { get; } = [];

    /// <summary>Enseignants actifs, pour le ComboBox "Professeur principal"
    /// (chargé et, depuis le 2026-10-04, réellement envoyé si une matière
    /// est aussi sélectionnée — voir le commentaire de tête).</summary>
    public ObservableCollection<EnseignantApiDto> EnseignantsDisponibles { get; } = [];

    /// <summary>Matières de l'établissement — alimente <see cref="MatieresChoix"/> (2026-10-04,
    /// généralisé le 2026-10-20, Point 7.2 de l'audit). Conservée séparément de MatieresChoix
    /// (plutôt que d'y lire directement les matières) car d'autres écrans de ce ViewModel
    /// pourraient en avoir besoin sans la case à cocher — même séparation que NiveauxDisponibles/
    /// NiveauSelectionne.</summary>
    public ObservableCollection<MatiereApiDto> MatieresDisponibles { get; } = [];

    /// <summary>Point 7.2 de l'audit — une ligne par matière de l'établissement, remplace la
    /// sélection simple ProfPrincipalSelectionne/MatiereSelectionnee. Voir le commentaire de tête
    /// de la classe.</summary>
    public ObservableCollection<MatiereChoixLigne> MatieresChoix { get; } = [];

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

    /// <summary>Point 7.2 de l'audit — erreur portée par la section "Matières enseignées"
    /// dans son ensemble (une ligne cochée sans enseignant choisi), pas par ligne : cohérent
    /// avec le fait qu'une AffectationEnseignant exige toujours les deux ensemble.</summary>
    [ObservableProperty]
    public partial string? MatiereErreur { get; set; }

    /// <summary>Salle habituelle (classes-nouveau.html:146-148). Facultative,
    /// envoyée pour de vrai depuis le 2026-09-20 — voir le commentaire de tête.</summary>
    [ObservableProperty]
    public partial string SalleHabituelle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? SalleHabituelleErreur { get; set; }

    /// <summary>Bornée à [1, 500] depuis le 2026-10-04 (voir le commentaire
    /// de tête) — arrondie à l'entier dès la saisie par
    /// <see cref="OnEffectifMaximumChanged"/>, jamais seulement au submit.</summary>
    [ObservableProperty]
    public partial decimal? EffectifMaximum { get; set; }

    [ObservableProperty]
    public partial string? EffectifMaximumErreur { get; set; }

    // ---------- Barre d'action ----------

    [ObservableProperty]
    public partial string StatutFormulaire { get; set; } = "Aucune modification enregistrée";

    // ---------- Validation vivante (2026-10-04) ----------

    partial void OnNomChanged(string value) { ValiderNom(); MarquerModifie(); }
    partial void OnCycleIndexChanged(int value) { ValiderCycle(); MarquerModifie(); }
    partial void OnNiveauSelectionneChanged(NiveauClasseApiDto? value) { ValiderNiveau(); MarquerModifie(); }
    partial void OnAnneeSelectionneeChanged(AnneeScolaireApiDto? value) { ValiderAnnee(); MarquerModifie(); }
    partial void OnTypeEnseignementIndexChanged(int value) => MarquerModifie();
    partial void OnSalleHabituelleChanged(string value) { ValiderSalleHabituelle(); MarquerModifie(); }

    /// <summary>Arrondit systématiquement à l'entier le plus proche avant de
    /// valider — une troncature silencieuse au submit (ancien comportement,
    /// "(int)EffectifMaximum.Value") aurait accepté une valeur décimale sans
    /// jamais le signaler. La ré-affectation ci-dessous redéclenche ce même
    /// gestionnaire une seconde fois avec une valeur déjà entière, qui ne
    /// boucle donc pas davantage.</summary>
    partial void OnEffectifMaximumChanged(decimal? value)
    {
        if (value is { } v && v != Math.Round(v))
        {
            EffectifMaximum = Math.Round(v, MidpointRounding.AwayFromZero);
            return;
        }

        ValiderEffectifMaximum();
        MarquerModifie();
    }

    private void MarquerModifie() => StatutFormulaire = "Modifications non enregistrées";

    private void ValiderNom() =>
        NomErreur = string.IsNullOrWhiteSpace(Nom) ? "Le nom de la classe est obligatoire."
            : Nom.Trim().Length > 100 ? "Le nom de la classe ne doit pas dépasser 100 caractères."
            : null;

    private void ValiderCycle() =>
        CycleErreur = CycleIndex < 0 ? "Le cycle est obligatoire." : null;

    private void ValiderNiveau() =>
        NiveauErreur = NiveauSelectionne is null ? "Le niveau de classe est obligatoire." : null;

    private void ValiderAnnee() =>
        AnneeErreur = AnneeSelectionnee is null ? "L'année scolaire est obligatoire." : null;

    /// <summary>Point 7.2 de l'audit — une ligne cochée sans enseignant choisi est refusée,
    /// même règle que l'ancien "MatiereSelectionnee obligatoire si un professeur est choisi",
    /// généralisée à N lignes au lieu d'une seule.</summary>
    private void ValiderMatiere() =>
        MatiereErreur = MatieresChoix.Any(l => l.EstCochee && l.EnseignantSelectionne is null)
            ? "Choisissez un enseignant pour chaque matière cochée."
            : null;

    /// <summary>Désigne la ligne titulaire (Point 7.2 de l'audit) — au plus une à la fois parmi
    /// les lignes cochées ; la désigner la coche automatiquement (le titulaire enseigne
    /// nécessairement cette matière à cette classe). Appelé UNIQUEMENT quand EstTitulaire
    /// vient de passer à true (voir la garde posée dans ChargerReferencesAsync) : jamais
    /// réentrant malgré la désactivation des autres lignes ci-dessous, qui redéclenche leur
    /// propre PropertyChanged avec EstTitulaire=false, ignoré par cette même garde.</summary>
    private void DesignerTitulaire(MatiereChoixLigne ligneTitulaire)
    {
        foreach (var ligne in MatieresChoix.Where(l => l != ligneTitulaire && l.EstTitulaire))
            ligne.EstTitulaire = false;

        ligneTitulaire.EstCochee = true;
    }

    private void ValiderSalleHabituelle() =>
        SalleHabituelleErreur = SalleHabituelle.Trim().Length > 100 ? "La salle habituelle ne doit pas dépasser 100 caractères." : null;

    private void ValiderEffectifMaximum() =>
        EffectifMaximumErreur = EffectifMaximum is null ? "L'effectif maximum est obligatoire."
            : EffectifMaximum.Value is < 1 or > 500 ? "L'effectif maximum doit être compris entre 1 et 500."
            : null;

    public ClassesNouveauViewModel()
        : this(
            ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<INiveauClasseRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IEnseignantRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IMatiereRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IAffectationEnseignantRepository>())
    {
    }

    public ClassesNouveauViewModel(
        IClasseRepository serviceClasses,
        INiveauClasseRepository serviceNiveauxClasses,
        IAnneeScolaireRepository serviceAnneesScolaires,
        IEnseignantRepository serviceEnseignants,
        IMatiereRepository serviceMatieres,
        IAffectationEnseignantRepository serviceAffectations)
    {
        _serviceClasses = serviceClasses;
        _serviceNiveauxClasses = serviceNiveauxClasses;
        _serviceAnneesScolaires = serviceAnneesScolaires;
        _serviceEnseignants = serviceEnseignants;
        _serviceMatieres = serviceMatieres;
        _serviceAffectations = serviceAffectations;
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
            var ct = CancellationToken.None;
            var tacheNiveaux = _serviceNiveauxClasses.ObtenirNiveauxClassesAsync(ct);
            var tacheAnnees = _serviceAnneesScolaires.ObtenirAnneesScolairesAsync(ct);
            var tacheEnseignants = _serviceEnseignants.ObtenirEnseignantsAsync(ct);
            var tacheMatieres = _serviceMatieres.ObtenirMatieresAsync(ct);
            await Task.WhenAll(tacheNiveaux, tacheAnnees, tacheEnseignants, tacheMatieres);

            NiveauxDisponibles.Clear();
            foreach (var niveau in tacheNiveaux.Result) NiveauxDisponibles.Add(niveau);

            AnneesDisponibles.Clear();
            foreach (var annee in tacheAnnees.Result) AnneesDisponibles.Add(annee);

            // Seuls les enseignants actifs ont vocation à être proposés
            // comme professeur principal d'une nouvelle classe.
            EnseignantsDisponibles.Clear();
            foreach (var enseignant in tacheEnseignants.Result.Where(e => e.Actif)) EnseignantsDisponibles.Add(enseignant);

            // !EstSupprime (Point 10.1 de l'audit, 2026-10-19) : une matière archivée ne doit
            // plus être proposable comme titulaire d'une NOUVELLE classe.
            MatieresDisponibles.Clear();
            foreach (var matiere in tacheMatieres.Result.Where(m => !m.EstSupprime)) MatieresDisponibles.Add(matiere);

            // Point 7.2 de l'audit — une ligne par matière disponible, construite une seule fois
            // (contrairement à AssignerFraisViewModel.RegenererPeriodesChoix, rien sur cet écran
            // n'ajoute de matière pendant la saisie).
            MatieresChoix.Clear();
            foreach (var matiere in MatieresDisponibles)
            {
                var ligne = new MatiereChoixLigne(matiere);
                ligne.PropertyChanged += (_, e) =>
                {
                    // ligne.EstTitulaire (pas seulement le nom de propriété) : DesignerTitulaire
                    // décoche les AUTRES lignes titulaires, ce qui redéclenche cet événement pour
                    // elles — sans cette garde, leur passage à false rappellerait DesignerTitulaire
                    // une seconde fois et déciderait à tort la ligne d'origine.
                    if (e.PropertyName == nameof(MatiereChoixLigne.EstTitulaire) && ligne.EstTitulaire) DesignerTitulaire(ligne);
                    ValiderMatiere();
                    MarquerModifie();
                };
                MatieresChoix.Add(ligne);
            }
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
    /// POST /api/classes si tout est valide. Si un professeur principal ET
    /// une matière sont renseignés, crée aussi réellement l'affectation de
    /// titulaire juste après (2026-10-04) — voir le commentaire de tête.
    /// </summary>
    [RelayCommand]
    private async Task Creer()
    {
        ValiderNom();
        ValiderCycle();
        ValiderNiveau();
        ValiderAnnee();
        ValiderMatiere();
        ValiderSalleHabituelle();
        ValiderEffectifMaximum();

        if (NomErreur is not null || CycleErreur is not null || NiveauErreur is not null
            || AnneeErreur is not null || MatiereErreur is not null || SalleHabituelleErreur is not null
            || EffectifMaximumErreur is not null)
        {
            StatutFormulaire = "Corrigez les champs en rouge avant d’enregistrer";
            return;
        }

        var nom = Nom;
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
            var classeId = await _serviceClasses.CreerClasseAsync(requete, CancellationToken.None);

            // Point 7.2 de l'audit — une AffectationEnseignant par matière cochée, au lieu
            // d'une seule au maximum ; EnseignantSelectionne est garanti non-null ici, la
            // validation (ValiderMatiere) ayant déjà refusé toute ligne cochée sans enseignant.
            foreach (var ligne in MatieresChoix.Where(l => l.EstCochee))
            {
                await _serviceAffectations.CreerAffectationEnseignantAsync(
                    new CreerAffectationEnseignantApiRequest(
                        ligne.EnseignantSelectionne!.Id, classeId, ligne.Matiere.Id, AnneeSelectionnee!.Id,
                        Coefficient: null, HeuresParSemaine: null, ProfesseurPrincipal: ligne.EstTitulaire),
                    CancellationToken.None);
            }

            Nom = string.Empty;
            CycleIndex = -1;
            NiveauSelectionne = null;
            AnneeSelectionnee = null;
            TypeEnseignementIndex = 0;
            foreach (var ligne in MatieresChoix)
            {
                ligne.EstCochee = false;
                ligne.EnseignantSelectionne = null;
                ligne.EstTitulaire = false;
            }
            SalleHabituelle = string.Empty;
            EffectifMaximum = null;
            StatutFormulaire = $"{nom} créée avec succès.";
        }
        catch (AppelApiEchoueException ex)
        {
            StatutFormulaire = $"Impossible de créer la classe : {ex.Message}";
        }
        catch (DomainException ex)
        {
            StatutFormulaire = $"Impossible de créer la classe : {ex.Message}";
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            StatutFormulaire = $"Impossible de créer la classe : {TraducteurErreurs.VersMessageHumain(ex)}";
        }
        finally
        {
            EstEnvoiEnCours = false;
        }
    }

    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnvoiEnCours) NavigationDemandee?.Invoke(this, "classes");
    }

    /// <summary>Appelé par le code-behind de la vue sur Breadcrumb.MaillonClique
    /// (le maillon "Classes", jamais le maillon courant "Nouvelle classe").</summary>
    public void RetournerVersListe()
    {
        if (!EstEnvoiEnCours) NavigationDemandee?.Invoke(this, "classes");
    }
}
