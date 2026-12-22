using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Classes;
using GenieSoft.Client.ViewModels.Enseignants;
using GenieSoft.Client.ViewModels.Eleves;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Une ligne de résultat de <see cref="RecherchePaletteViewModel"/>, quelle que soit sa
/// catégorie (écran, élève, enseignant, classe) — <see cref="Selectionner"/> encapsule le geste
/// propre à chaque catégorie (poser le bon Contexte* puis fermer avec la bonne clé de navigation,
/// ou fermer directement avec une clé d'écran), pour que la vue ne porte qu'un seul type de ligne
/// et une seule commande, quelle que soit la catégorie cliquée.</summary>
public sealed record ResultatRecherche(string Titre, string SousTitre, string IconeCle, Action Selectionner);

/// <summary>
/// Palette de recherche globale de la sidebar (RAPPORT.md §91) — remplace le bouton
/// "sidebar-search" purement décoratif (Resources/Controls/AppShell.axaml, aucune palette de
/// commandes réelle derrière, hors périmètre jusqu'ici). Cherche parmi les écrans de la sidebar
/// (navigation) et parmi Élèves/Enseignants/Classes déjà en cache SQLite local (jamais d'appel
/// réseau — ObtenirElevesAsync/ObtenirEnseignantsAsync/ObtenirClassesAsync sont résolus par DI vers
/// les implémentations *Local, voir EnregistrementServices), chargés UNE SEULE FOIS à l'ouverture
/// puis filtrés en mémoire à chaque frappe (même convention que ElevesListeViewModel.TermeRecherche :
/// Contains OrdinalIgnoreCase, pas de normalisation d'accents — rien d'autre dans l'application n'en
/// fait, une recherche plus "intelligente" que le reste de l'appli serait incohérente).
///
/// Chaque sélection construit le MÊME objet que la liste d'origine utiliserait (EleveLigne/
/// EnseignantLigne/ClasseCarte), à partir des seuls champs que le DTO de cache fournit réellement —
/// jamais de valeur devinée. Pour ClasseCarte, Titulaire*/EffectifActuel restent vides/à 0 : la
/// Fiche classe recharge elle-même ces données réelles dès sa construction (ClassesFicheViewModel.
/// ChargerAsync), donc cette valeur de départ n'est visible qu'une fraction de seconde — même choix
/// déjà documenté pour TableauDeBordEnseignantViewModel.VoirClasse (RAPPORT.md §80).</summary>
public sealed partial class RecherchePaletteViewModel : ModalViewModelBase<string>
{
    private const int MaxResultatsParCategorie = 6;

    /// <summary>Reprise exacte de Controls/AppShell.cs (GroupesParDefaut) : mêmes clés, mêmes
    /// libellés, même ordre — une seule source de vérité existait déjà pour la sidebar, celle-ci se
    /// contente de chercher dedans plutôt que de la dupliquer silencieusement.</summary>
    private static readonly IReadOnlyList<(string Libelle, string Cle, string IconeCle)> Ecrans =
    [
        ("Tableau de bord", "tableau-de-bord", "IconDashboard"),
        ("Élèves", "eleves", "IconUsers"),
        ("Enseignants", "enseignants", "IconUserCheck"),
        ("Classes", "classes", "IconLayers"),
        ("Emploi du temps", "emploi-du-temps", "IconCalendar"),
        ("Stages", "stages", "IconBuilding"),
        ("Matières", "matieres", "IconBook"),
        ("Notes & bulletins", "notes", "IconEdit"),
        ("Présences", "presences", "IconAttendance"),
        ("Examens nationaux", "examens", "IconGraduationCap"),
        ("Finances", "finances", "IconWallet"),
        ("Documents", "documents", "IconFileText"),
        ("Statistiques", "statistiques", "IconBarChart"),
        ("Utilisateurs", "utilisateurs", "IconKey"),
        ("Paramètres", "parametres", "IconSliders"),
        ("Anomalies de synchronisation", "anomalies-synchronisation", "IconAlertTriangle"),
    ];

    private readonly IEleveRepository _serviceEleves;
    private readonly IEnseignantRepository _serviceEnseignants;
    private readonly IClasseRepository _serviceClasses;

    private IReadOnlyList<EleveApiDto> _eleves = [];
    private IReadOnlyList<EnseignantApiDto> _enseignants = [];
    private IReadOnlyList<ClasseApiDto> _classes = [];

    [ObservableProperty]
    public partial string TermeRecherche { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool EstEnChargement { get; set; } = true;

    [ObservableProperty]
    public partial string? ErreurChargement { get; set; }

    public ObservableCollection<ResultatRecherche> ResultatsEcrans { get; } = [];
    public ObservableCollection<ResultatRecherche> ResultatsEleves { get; } = [];
    public ObservableCollection<ResultatRecherche> ResultatsEnseignants { get; } = [];
    public ObservableCollection<ResultatRecherche> ResultatsClasses { get; } = [];

    /// <summary>État vide RÉEL (une recherche saisie, aucun résultat nulle part) — distinct de
    /// l'état initial (aucun terme saisi encore), qui n'affiche aucun message, juste les 4 listes
    /// vides sans ponctuation inutile.</summary>
    public bool AucunResultat =>
        !EstEnChargement && ErreurChargement is null && !string.IsNullOrWhiteSpace(TermeRecherche) &&
        ResultatsEcrans.Count == 0 && ResultatsEleves.Count == 0 &&
        ResultatsEnseignants.Count == 0 && ResultatsClasses.Count == 0;

    /// <summary>Les 4 propriétés ci-dessous pilotent la visibilité de chaque section de la vue (en-
    /// tête + liste) — un ObservableCollection ne notifie personne d'autre que lui-même quand son
    /// Count change, donc RecalculerResultats() déclenche explicitement ces 4 notifications (même
    /// convention que EstVide sur AnomaliesSynchronisationViewModel : une propriété booléenne
    /// explicite, jamais une conversion de Count en booléen côté XAML).</summary>
    public bool AResultatsEcrans => ResultatsEcrans.Count > 0;
    public bool AResultatsEleves => ResultatsEleves.Count > 0;
    public bool AResultatsEnseignants => ResultatsEnseignants.Count > 0;
    public bool AResultatsClasses => ResultatsClasses.Count > 0;

    public RecherchePaletteViewModel(
        IEleveRepository serviceEleves, IEnseignantRepository serviceEnseignants, IClasseRepository serviceClasses)
    {
        _serviceEleves = serviceEleves;
        _serviceEnseignants = serviceEnseignants;
        _serviceClasses = serviceClasses;

        _ = ChargerAsync();
    }

    private async Task ChargerAsync()
    {
        try
        {
            var tacheEleves = _serviceEleves.ObtenirElevesAsync(CancellationToken.None);
            var tacheEnseignants = _serviceEnseignants.ObtenirEnseignantsAsync(CancellationToken.None);
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(CancellationToken.None);
            await Task.WhenAll(tacheEleves, tacheEnseignants, tacheClasses);

            _eleves = tacheEleves.Result;
            _enseignants = tacheEnseignants.Result;
            // Travail 24c : les classes de l'année affichée (la classe préparée pour l'année suivante porte le même nom).
            _classes = tacheClasses.Result.Where(c => AnneeActive.Selectionnee is not { } annee || c.AnneeScolaireId == annee.Id).ToList();
        }
        catch (Exception ex)
        {
            ErreurChargement = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnChargement = false;
            RecalculerResultats();
        }
    }

    partial void OnTermeRechercheChanged(string value) => RecalculerResultats();

    private void RecalculerResultats()
    {
        ResultatsEcrans.Clear();
        ResultatsEleves.Clear();
        ResultatsEnseignants.Clear();
        ResultatsClasses.Clear();

        var terme = TermeRecherche.Trim();
        if (terme.Length == 0)
        {
            NotifierCompteurs();
            return;
        }

        foreach (var ecran in Ecrans)
        {
            if (ResultatsEcrans.Count >= MaxResultatsParCategorie) break;
            if (!ecran.Libelle.Contains(terme, StringComparison.OrdinalIgnoreCase)) continue;

            var cle = ecran.Cle;
            ResultatsEcrans.Add(new ResultatRecherche(ecran.Libelle, "Écran", ecran.IconeCle, () => Fermer(cle)));
        }

        foreach (var eleve in _eleves)
        {
            if (ResultatsEleves.Count >= MaxResultatsParCategorie) break;
            if (!CorrespondA(terme, eleve.Prenom, eleve.Nom, eleve.NumeroMatricule)) continue;

            var dto = eleve;
            ResultatsEleves.Add(new ResultatRecherche(
                $"{dto.Prenom} {dto.Nom}", dto.NumeroMatricule is { Length: > 0 } m ? $"Élève · {m}" : "Élève · sans matricule", "IconUsers", () => SelectionnerEleve(dto)));
        }

        foreach (var enseignant in _enseignants)
        {
            if (ResultatsEnseignants.Count >= MaxResultatsParCategorie) break;
            if (!CorrespondA(terme, enseignant.Prenom, enseignant.Nom, enseignant.CodeEnseignant)) continue;

            var dto = enseignant;
            var sousTitre = dto.CodeEnseignant is null ? "Enseignant" : $"Enseignant · {dto.CodeEnseignant}";
            ResultatsEnseignants.Add(new ResultatRecherche(
                $"{dto.Prenom} {dto.Nom}", sousTitre, "IconUserCheck", () => SelectionnerEnseignant(dto)));
        }

        foreach (var classe in _classes)
        {
            if (ResultatsClasses.Count >= MaxResultatsParCategorie) break;
            if (!classe.Nom.Contains(terme, StringComparison.OrdinalIgnoreCase)) continue;

            var dto = classe;
            ResultatsClasses.Add(new ResultatRecherche(dto.Nom, "Classe", "IconLayers", () => SelectionnerClasse(dto)));
        }

        NotifierCompteurs();
    }

    private void NotifierCompteurs()
    {
        OnPropertyChanged(nameof(AucunResultat));
        OnPropertyChanged(nameof(AResultatsEcrans));
        OnPropertyChanged(nameof(AResultatsEleves));
        OnPropertyChanged(nameof(AResultatsEnseignants));
        OnPropertyChanged(nameof(AResultatsClasses));
    }

    private static bool CorrespondA(string terme, string prenom, string nom, string? code) =>
        prenom.Contains(terme, StringComparison.OrdinalIgnoreCase) ||
        nom.Contains(terme, StringComparison.OrdinalIgnoreCase) ||
        $"{prenom} {nom}".Contains(terme, StringComparison.OrdinalIgnoreCase) ||
        (code is not null && code.Contains(terme, StringComparison.OrdinalIgnoreCase));

    private void SelectionnerEleve(EleveApiDto dto)
    {
        ContexteFicheEleve.Prochain = new EleveLigne(
            dto.Id, dto.Prenom, dto.Nom, dto.NumeroMatricule, dto.Actif,
            dto.DateNaissance ?? default, dto.Sexe, dto.LieuNaissance, dto.EtablissementPrecedent, dto.PhotoNomFichier, dto.Adresse);
        Fermer("eleves-fiche");
    }

    private void SelectionnerEnseignant(EnseignantApiDto dto)
    {
        ContexteFicheEnseignant.Prochain = EnseignantLigne.De(dto);
        Fermer("enseignants-fiche");
    }

    private void SelectionnerClasse(ClasseApiDto dto)
    {
        ContexteFicheClasse.Prochain = new ClasseCarte(
            dto.Id, dto.Nom, dto.Cycle, dto.TypeEnseignement, dto.Capacite, dto.Salle,
            dto.NiveauClasseId, dto.AnneeScolaireId,
            titulaireEnseignantId: null, titulaireNom: null, titulaireMatiereId: null, titulaireMatiere: null,
            effectifActuel: 0);
        Fermer("classes-fiche");
    }

    [RelayCommand]
    private void Selectionner(ResultatRecherche resultat) => resultat.Selectionner();

    /// <summary>Lié à un bouton invisible IsDefault="True" (RecherchePaletteView.axaml) : Entrée
    /// sélectionne le premier résultat visible, dans l'ordre Écrans puis Élèves puis Enseignants
    /// puis Classes — ordre de priorité délibéré, une navigation directe étant le geste le plus
    /// probable derrière une frappe au clavier plutôt qu'à la souris.</summary>
    [RelayCommand]
    private void ValiderPremierResultat()
    {
        var premier = ResultatsEcrans.FirstOrDefault() ?? ResultatsEleves.FirstOrDefault() ??
            ResultatsEnseignants.FirstOrDefault() ?? ResultatsClasses.FirstOrDefault();
        premier?.Selectionner();
    }

    /// <summary>Lié au bouton invisible IsCancel="True" (RecherchePaletteView.axaml) : Échap ferme
    /// sans naviguer — même mécanisme Avalonia déjà éprouvé par ConfirmationView (IsCancel).</summary>
    [RelayCommand]
    private void Annuler() => Fermer(null);
}
