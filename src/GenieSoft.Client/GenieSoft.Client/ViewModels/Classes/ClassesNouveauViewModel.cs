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
using GenieSoft.Domain.Regles;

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
/// - "Professeur principal" devenait réellement assignable à la création
///   (un seul couple titulaire + matière).
///
/// Point 7.2 de l'audit (2026-10-22) : une classe a PLUSIEURS matières. Le
/// couple unique « Professeur principal + Matière » est remplacé par la
/// section « Matières enseignées » (<see cref="Matieres"/>) : on coche les
/// matières de la classe, on choisit l'enseignant de chacune, et le titulaire
/// est l'une d'elles (drapeau sur son affectation). Les affectations sont
/// créées juste après la classe ; si l'une échoue, la classe n'est pas
/// annoncée en échec (elle existe) mais le message nomme les matières à
/// compléter depuis « Modifier ».
/// - Message d'échec contextualisé : "Impossible de créer la classe :
///   {raison}" au lieu du texte brut de l'exception seul.
/// - Message de succès personnalisé, nommant la classe créée.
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

    /// <summary>Tous les niveaux chargés ; <see cref="NiveauxDisponibles"/> ne montre que ceux du cycle choisi
    /// (un niveau « 3e » du collège ne fait pas une classe du primaire).</summary>
    private IReadOnlyList<NiveauClasseApiDto> _tousLesNiveaux = [];
    private List<ClasseApiDto> _classesExistantes = [];

    public ObservableCollection<NiveauClasseApiDto> NiveauxDisponibles { get; } = [];
    public ObservableCollection<AnneeScolaireApiDto> AnneesDisponibles { get; } = [];

    public string TexteChoixNiveau =>
        CycleIndex < 0 ? "Choisissez d'abord le cycle"
        : NiveauxDisponibles.Count == 0 ? "Aucun niveau dans ce cycle (Paramètres › Niveaux et filières)"
        : "Sélectionner…";

    /// <summary>« Matières enseignées » (Point 7.2) : une ligne par matière avec son enseignant, et le
    /// titulaire choisi parmi elles. Alimentée au chargement des références.</summary>
    public SelectionMatieresEnseignees Matieres { get; } = new();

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
    /// L'ordre des 4 ComboBoxItem (Primaire/Collège/Lycée/Jardin d'enfants) correspond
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

    /// <summary>Travail 8 : le type de l'école s'impose à chaque classe ; la liste n'apparaît que s'il n'est pas encore choisi.</summary>
    [ObservableProperty]
    public partial TypeEnseignementApi? TypeEnseignementEcole { get; set; }

    public bool ChoixTypeEnseignementVisible => TypeEnseignementEcole is null;

    public string TexteTypeEnseignementEcole => TypeEnseignementEcole == TypeEnseignementApi.Professionnel ? "Professionnel" : "Général";

    partial void OnTypeEnseignementEcoleChanged(TypeEnseignementApi? value)
    {
        if (value is { } type) TypeEnseignementIndex = (int)type;
        OnPropertyChanged(nameof(ChoixTypeEnseignementVisible));
        OnPropertyChanged(nameof(TexteTypeEnseignementEcole));
    }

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
    partial void OnCycleIndexChanged(int value) { ValiderCycle(); FiltrerNiveaux(); MarquerModifie(); }

    private void FiltrerNiveaux()
    {
        NiveauxDisponibles.Clear();
        foreach (var niveau in _tousLesNiveaux.Where(n => (int)n.Cycle == CycleIndex)) NiveauxDisponibles.Add(niveau);
        if (NiveauSelectionne is { } choisi && !NiveauxDisponibles.Contains(choisi)) NiveauSelectionne = null;
        OnPropertyChanged(nameof(TexteChoixNiveau));
    }
    partial void OnNiveauSelectionneChanged(NiveauClasseApiDto? value) { ValiderNiveau(); MarquerModifie(); }
    partial void OnAnneeSelectionneeChanged(AnneeScolaireApiDto? value)
    {
        ValiderAnnee();
        if (!string.IsNullOrWhiteSpace(Nom)) ValiderNom(); // le doublon dépend de l'année
        MarquerModifie();
    }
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
            : AnneeSelectionnee is { } annee
                ? ReglesNomClasse.Doublon(Nom, _classesExistantes.Where(c => c.AnneeScolaireId == annee.Id && !c.EstSupprime).Select(c => c.Nom))
                : null;

    private void ValiderCycle() =>
        CycleErreur = CycleIndex < 0 ? "Le cycle est obligatoire." : null;

    private void ValiderNiveau() =>
        NiveauErreur = NiveauSelectionne is null ? "Le niveau de classe est obligatoire." : null;

    private void ValiderAnnee() =>
        AnneeErreur = AnneeSelectionnee is null ? "L'année scolaire est obligatoire." : null;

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
        Matieres.SelectionModifiee += (_, _) => MarquerModifie();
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
            TypeEnseignementEcole = await ProfilEnseignement.LireAsync();
            var tacheNiveaux = _serviceNiveauxClasses.ObtenirNiveauxClassesAsync(ct);
            var tacheAnnees = _serviceAnneesScolaires.ObtenirAnneesScolairesAsync(ct);
            var tacheEnseignants = _serviceEnseignants.ObtenirEnseignantsAsync(ct);
            var tacheMatieres = _serviceMatieres.ObtenirMatieresAsync(ct);
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            await Task.WhenAll(tacheNiveaux, tacheAnnees, tacheEnseignants, tacheMatieres, tacheClasses);

            _tousLesNiveaux = tacheNiveaux.Result;
            _classesExistantes = tacheClasses.Result.ToList();
            FiltrerNiveaux();

            AnneesDisponibles.Clear();
            foreach (var annee in tacheAnnees.Result) AnneesDisponibles.Add(annee);

            // Seuls les enseignants actifs et les matières non archivées (Point 10.1) sont proposables
            // pour une NOUVELLE classe : SelectionMatieresEnseignees fait ce tri.
            Matieres.Charger(tacheMatieres.Result, tacheEnseignants.Result, []);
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
    /// POST /api/classes si tout est valide, puis crée une affectation par
    /// matière cochée (dont le titulaire) — voir le commentaire de tête.
    /// </summary>
    [RelayCommand]
    private async Task Creer()
    {
        ValiderNom();
        ValiderCycle();
        ValiderNiveau();
        ValiderAnnee();
        var matieresValides = Matieres.Valider();
        ValiderSalleHabituelle();
        ValiderEffectifMaximum();

        if (NomErreur is not null || CycleErreur is not null || NiveauErreur is not null
            || AnneeErreur is not null || !matieresValides || SalleHabituelleErreur is not null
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
            _classesExistantes.Add(new ClasseApiDto(classeId, requete.Nom, requete.NiveauClasseId, null, requete.AnneeScolaireId,
                requete.Capacite, requete.Cycle, requete.TypeEnseignement, requete.Salle));

            var nombreMatieres = Matieres.Lignes.Count(l => l.EstComplete);
            IReadOnlyList<string> echecs = nombreMatieres == 0
                ? []
                : await Matieres.AppliquerAsync(_serviceAffectations, classeId, AnneeSelectionnee!.Id, [], CancellationToken.None);

            Nom = string.Empty;
            CycleIndex = -1;
            NiveauSelectionne = null;
            AnneeSelectionnee = null;
            TypeEnseignementIndex = TypeEnseignementEcole is { } typeEcole ? (int)typeEcole : 0;
            Matieres.Reinitialiser();
            SalleHabituelle = string.Empty;
            EffectifMaximum = null;

            // La classe existe dans tous les cas : le formulaire repart vide pour qu'un second clic ne
            // la recrée pas, et le message dit exactement ce qui reste à faire.
            StatutFormulaire = echecs.Count > 0
                ? $"{nom} a été créée, mais certaines matières n'ont pas pu être affectées : {SelectionMatieresEnseignees.ResumerEchecs(echecs)} Ouvrez « Modifier » pour les compléter."
                : nombreMatieres == 0
                    ? $"{nom} créée avec succès."
                    : $"{nom} créée avec succès, avec {nombreMatieres} {(nombreMatieres == 1 ? "matière" : "matières")}."; ServiceNotifications.Instance.Succes(StatutFormulaire);
        }
        catch (AppelApiEchoueException ex)
        {
            StatutFormulaire = $"Impossible de créer la classe : {ex.Message}"; ServiceNotifications.Instance.Echec(StatutFormulaire);
        }
        catch (DomainException ex)
        {
            StatutFormulaire = $"Impossible de créer la classe : {ex.Message}"; ServiceNotifications.Instance.Echec(StatutFormulaire);
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            StatutFormulaire = $"Impossible de créer la classe : {TraducteurErreurs.VersMessageHumain(ex)}"; ServiceNotifications.Instance.Echec(StatutFormulaire);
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
