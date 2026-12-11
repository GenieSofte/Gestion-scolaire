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
using GenieSoft.Client.ViewModels.Classes;
using GenieSoft.Client.ViewModels.Eleves;
using GenieSoft.Client.ViewModels.Enseignants;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels;

/// <summary>Une année proposée dans le sélecteur du tableau de bord.</summary>
public sealed record AnneeOption(Guid Id, string Libelle, bool EstEnCours)
{
    public override string ToString() => EstEnCours ? $"{Libelle} (en cours)" : Libelle;
}

/// <summary>
/// Alimente TableauDeBordEnseignantView : le tableau de bord d'un enseignant, atteint depuis EnseignantsFicheViewModel.VoirTableauDeBordCommand (RAPPORT.md §107 audit, §108 implémentation).
///
/// Refonte du 2026-10-16 : cet écran est la vue d'un enseignant PAR l'administration (la connexion de l'enseignant en libre-service est un autre chantier, §16) — le titre le dit
/// (« Tableau de bord · {nom} », pastille « Vue administration ») au lieu de saluer l'enseignant qui n'est pas celui qui regarde. Avant : toutes les présences, évaluations, inscriptions et
/// créneaux de l'établissement étaient lus puis filtrés en mémoire, toutes années confondues ; désormais chaque panneau lit SEULEMENT les lignes de l'enseignant pour l'ANNÉE choisie
/// (<see cref="IServiceFicheEnseignant"/>), se charge, se vide ou échoue indépendamment (<see cref="SectionFiche{T}"/>) avec « Réessayer », et n'affiche aucun texte technique.
/// « Attention requise » n'affiche que ce qui existe (jamais « 0 évaluation(s) ») ; l'horloge est injectable (tests), un seul « maintenant » pour le jour, les créneaux et la fenêtre des absences.
/// </summary>
public sealed partial class TableauDeBordEnseignantViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IServiceFicheEnseignant _fiche;
    private readonly IClasseRepository _classes;
    private readonly Func<DateTime> _maintenant;
    private readonly EnseignantLigne? _enseignant;
    private readonly Guid _enseignantId;

    private bool _initialisation;
    private int _delaiJustificationJours = 5;
    private string _nomEtablissement = "—";
    private SignauxEnseignant? _signaux;

    public string NomAffiche { get; }

    /// <summary>« Tableau de bord · Awa Kader » : l'écran dit de QUI il s'agit.</summary>
    public string Titre => $"Tableau de bord · {NomAffiche}";

    /// <summary>« Enseignants › nom › Tableau de bord » : « Enseignants » ramène à la liste, le nom à la fiche.</summary>
    public IReadOnlyList<Controls.BreadcrumbItem> FilAriane =>
        [new("Enseignants", false), new(NomAffiche, false), new("Tableau de bord", true)];

    [RelayCommand]
    private void MaillonFilAriane(Controls.BreadcrumbItem? maillon)
    {
        if (maillon?.Texte == "Enseignants" || _enseignantId == Guid.Empty)
        {
            RetourListe();
        }
        else
        {
            VoirFicheEnseignant();
        }
    }

    // ---------- État global ----------

    [ObservableProperty]
    public partial bool EstChargement { get; set; } = true;

    /// <summary>Message quand l'écran lui-même ne peut pas s'afficher (aucun enseignant, session fermée).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AErreurIdentite))]
    [NotifyPropertyChangedFor(nameof(TableauAffichable))]
    public partial string? ErreurIdentite { get; set; }

    public bool AErreurIdentite => ErreurIdentite is not null;

    public bool TableauAffichable => ErreurIdentite is null;

    [ObservableProperty]
    public partial bool EstCompact { get; set; }

    /// <summary>Écran de largeur moyenne (moins de 1000 px) : les cartes de chiffres passent par deux, pour que leur détail (« 32 en 3ème A · 28 en 4ème B ») ne soit pas coupé.</summary>
    [ObservableProperty]
    public partial bool EstMoyen { get; set; }

    /// <summary>Écran très étroit (téléphone) : les cartes de chiffres passent sur une seule colonne.</summary>
    [ObservableProperty]
    public partial bool EstTresEtroit { get; set; }

    /// <summary>« Complexe Scolaire Le Sahel · Année 2026–2027 » : établissement et année CHOISIE.</summary>
    [ObservableProperty]
    public partial string EtablissementEtAnneeAffiche { get; set; } = "…";

    /// <summary>Échec d'une navigation (la fiche d'une classe n'a pas pu s'ouvrir), en français et sans détail technique.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AUnEchec))]
    public partial string? MessageEchec { get; set; }
    partial void OnMessageEchecChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Echec(value); } // notification flottante (RAPPORT §205)

    public bool AUnEchec => MessageEchec is not null;

    // ---------- Année ----------

    public ObservableCollection<AnneeOption> Annees { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AUneAnnee))]
    public partial AnneeOption? AnneeSelectionnee { get; set; }

    public bool AUneAnnee => AnneeSelectionnee is not null;

    // ---------- Cartes de chiffres ----------

    [ObservableProperty]
    public partial string ClassesValeur { get; set; } = "…";

    [ObservableProperty]
    public partial string ClassesDetail { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ElevesValeur { get; set; } = "…";

    [ObservableProperty]
    public partial string ElevesDetail { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CoursValeur { get; set; } = "…";

    [ObservableProperty]
    public partial string CoursDetail { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string AbsencesValeur { get; set; } = "…";

    [ObservableProperty]
    public partial string AbsencesDetail { get; set; } = string.Empty;

    // ---------- Panneaux ----------

    public SectionFiche<IReadOnlyList<ClasseTableauLigne>> Classes { get; }
    public SectionFiche<PlanningAffichage> Planning { get; }
    public SectionFiche<IReadOnlyList<ItemAttention>> Attention { get; }

    /// <summary>Lecture initiale (établissement, années, puis panneaux) : les tests l'attendent ; l'écran la lance à la construction.</summary>
    public Task ChargementInitial { get; private set; }

    /// <summary>Dernier rechargement déclenché par un changement d'année (observable par les tests).</summary>
    public Task ChargementAnnee { get; private set; } = Task.CompletedTask;

    public TableauDeBordEnseignantViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IServiceFicheEnseignant>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>())
    {
    }

    public TableauDeBordEnseignantViewModel(IServiceFicheEnseignant fiche, IClasseRepository classes, Func<DateTime>? maintenant = null)
    {
        _fiche = fiche;
        _classes = classes;
        _maintenant = maintenant ?? (() => DateTime.Now);

        var contexte = ContexteTableauDeBordEnseignant.Prochain;
        ContexteTableauDeBordEnseignant.Prochain = null;

        _enseignant = contexte;
        _enseignantId = contexte?.Id ?? Guid.Empty;
        // Sans enseignant transmis, l'écran n'invente RIEN : libellé neutre, puis un message clair (ErreurIdentite).
        NomAffiche = contexte?.Nom ?? "Enseignant";

        Classes = new(
            async ct =>
            {
                var affectations = await _fiche.ObtenirAffectationsAsync(_enseignantId, AnneeSelectionnee?.Id ?? Guid.Empty, ct);
                return PresentationFicheEnseignant.ClassesTableau(affectations);
            },
            () => AnneeSelectionnee is null
                ? "Aucune année scolaire n'est configurée pour cet établissement."
                : $"Aucune classe n'est affectée à {NomAffiche} pour l'année {AnneeSelectionnee.Libelle}.",
            () => $"Les classes de {NomAffiche} n'ont pas pu être chargées.",
            l => l.Count == 0);

        Planning = new(
            async ct =>
            {
                var creneaux = await _fiche.ObtenirCreneauxAsync(_enseignantId, AnneeSelectionnee?.Id ?? Guid.Empty, ct);
                return AnneeSelectionnee is { EstEnCours: false } autre
                    ? PresentationFicheEnseignant.PlanningAutreAnnee(autre.Libelle, creneaux)
                    : PresentationFicheEnseignant.Planning(creneaux, _maintenant());
            },
            () => "L'emploi du temps n'est pas disponible.",
            () => $"L'emploi du temps de {NomAffiche} n'a pas pu être chargé.");

        Attention = new(
            async ct =>
            {
                var signaux = await _fiche.ObtenirSignauxAsync(_enseignantId, [AnneeSelectionnee?.Id ?? Guid.Empty], _maintenant(), ct);
                _signaux = signaux;
                return PresentationFicheEnseignant.Attention(signaux, _delaiJustificationJours);
            },
            () => "Tout est à jour : aucune absence à justifier ni évaluation en brouillon.",
            () => $"Les points d'attention de {NomAffiche} n'ont pas pu être calculés.",
            i => i.Count == 0);

        // Les cartes de chiffres suivent l'état de leur panneau — aussi après un « Réessayer » (qui ne passe pas par ChargerPanneauxAsync).
        Classes.PropertyChanged += (_, e) => SurChangementPanneau(e.PropertyName);
        Planning.PropertyChanged += (_, e) => SurChangementPanneau(e.PropertyName);
        Attention.PropertyChanged += (_, e) => SurChangementPanneau(e.PropertyName);

        ChargementInitial = ChargerAsync();
    }

    private void SurChangementPanneau(string? propriete)
    {
        if (propriete == nameof(ISectionFiche.Etat))
        {
            AppliquerChiffres();
        }
    }

    // ====================================================================================================
    // Chargement
    // ====================================================================================================

    private async Task ChargerAsync()
    {
        EstChargement = true;
        ErreurIdentite = null;

        try
        {
            if (_enseignant is null)
            {
                ErreurIdentite = "Aucun enseignant n'est sélectionné. Ouvrez le tableau de bord depuis la fiche d'un enseignant.";
                return;
            }

            if (!SessionUtilisateur.EstConnecte)
            {
                ErreurIdentite = "Votre session n'est plus ouverte. Reconnectez-vous pour consulter ce tableau de bord.";
                return;
            }

            await ChargerEtablissementEtAnneesAsync();
            await ChargerPanneauxAsync();
        }
        finally
        {
            EstChargement = false;
        }
    }

    /// <summary>Établissement, délai de justification et années. Un échec n'empêche pas le reste : les panneaux disent alors qu'aucune année n'est disponible.</summary>
    private async Task ChargerEtablissementEtAnneesAsync()
    {
        _initialisation = true;
        try
        {
            var etablissement = await _fiche.ObtenirEtablissementAsync(CancellationToken.None);
            _nomEtablissement = etablissement.NomEtablissement;
            _delaiJustificationJours = etablissement.DelaiJustificationJours;

            var annees = await _fiche.ObtenirAnneesAsync(CancellationToken.None);
            var aujourdHui = _maintenant();
            Annees.Clear();
            foreach (var a in annees)
            {
                Annees.Add(new AnneeOption(a.Id, a.Libelle, a.EstEnCoursLe(aujourdHui)));
            }

            // L'année en cours si elle existe, sinon la plus récente (la liste est triée de la plus récente à la plus ancienne).
            AnneeSelectionnee = Annees.FirstOrDefault(a => a.Id == AnneeActive.Selectionnee?.Id) ?? Annees.FirstOrDefault(a => a.EstEnCours) ?? Annees.FirstOrDefault(); // Travail 24c
        }
        catch (Exception)
        {
            _nomEtablissement = "—";
            Annees.Clear();
            AnneeSelectionnee = null;
        }
        finally
        {
            _initialisation = false;
        }

        MettreAJourEyebrow();
    }

    private void MettreAJourEyebrow() =>
        EtablissementEtAnneeAffiche = AnneeSelectionnee is null ? _nomEtablissement : $"{_nomEtablissement} · Année {AnneeSelectionnee.Libelle}";

    partial void OnAnneeSelectionneeChanged(AnneeOption? value)
    {
        if (_initialisation || _enseignant is null || ErreurIdentite is not null)
        {
            return;
        }

        MettreAJourEyebrow();
        ChargementAnnee = ChargerPanneauxAsync();
    }

    private async Task ChargerPanneauxAsync()
    {
        _signaux = null;
        await Task.WhenAll(Classes.ChargerAsync(), Planning.ChargerAsync(), Attention.ChargerAsync());
        AppliquerChiffres();
    }

    /// <summary>Les cartes de chiffres suivent l'état de leur panneau : la valeur quand il a des données, « 0 » quand il est vide, « — » quand sa lecture a échoué (jamais un faux zéro).</summary>
    private void AppliquerChiffres()
    {
        if (Classes.EstChargement)
        {
            ClassesValeur = ElevesValeur = "…";
            ClassesDetail = ElevesDetail = string.Empty;
        }
        else if (Classes.AErreur)
        {
            ClassesValeur = ElevesValeur = "—";
            ClassesDetail = ElevesDetail = "Indisponible";
        }
        else
        {
            var classes = Classes.Donnees ?? [];
            ClassesValeur = classes.Count.ToString();
            ClassesDetail = PresentationFicheEnseignant.ClassesResume(classes);
            ElevesValeur = classes.Sum(c => c.Effectif).ToString();
            ElevesDetail = PresentationFicheEnseignant.ElevesSuivisDetail(classes);
        }

        if (Planning.EstChargement)
        {
            CoursValeur = "…";
            CoursDetail = string.Empty;
        }
        else if (Planning.AErreur)
        {
            CoursValeur = "—";
            CoursDetail = "Indisponible";
        }
        else if (AnneeSelectionnee is { EstEnCours: false })
        {
            CoursValeur = "—";
            CoursDetail = "Hors année en cours";
        }
        else
        {
            CoursValeur = (Planning.Donnees?.Cours.Count ?? 0).ToString();
            CoursDetail = Planning.Donnees?.Jour ?? string.Empty;
        }

        if (Attention.EstChargement)
        {
            AbsencesValeur = "…";
            AbsencesDetail = string.Empty;
        }
        else if (Attention.AErreur || _signaux is null)
        {
            AbsencesValeur = "—";
            AbsencesDetail = "Indisponible";
        }
        else
        {
            AbsencesValeur = _signaux.NombreAbsencesEnAttente.ToString();
            AbsencesDetail = _signaux.NombreAbsencesEnAttente == 0
                ? "Aucune absence en attente de justification"
                : $"{string.Join(" · ", _signaux.AbsencesEnAttente.Select(a => a.Classe))} · en attente de justification";
        }
    }

    // ====================================================================================================
    // Navigation
    // ====================================================================================================

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    [RelayCommand]
    private void FermerMessage() => MessageEchec = null;

    /// <summary>Quand l'écran n'a pas d'enseignant : retour à la liste.</summary>
    [RelayCommand]
    private void RetourListe() => NavigationDemandee?.Invoke(this, "enseignants");

    /// <summary>« Retour à la fiche » (et accès rapide « Ma fiche enseignant ») : la fiche relit l'identité en base, la ligne transmise sert seulement à l'identifier.</summary>
    [RelayCommand]
    private void VoirFicheEnseignant()
    {
        if (_enseignantId == Guid.Empty) return;
        ContexteFicheEnseignant.Prochain = _enseignant;
        NavigationDemandee?.Invoke(this, "enseignants-fiche");
    }

    /// <summary>Bouton « Semaine complète » du panneau emploi du temps.</summary>
    [RelayCommand]
    private void VoirSemaineComplete()
    {
        if (_enseignantId == Guid.Empty) return;
        ContexteEmploiDuTempsEnseignant.Prochain = (_enseignantId, NomAffiche);
        NavigationDemandee?.Invoke(this, "enseignants-emploi-du-temps");
    }

    /// <summary>Carte « Mes classes » : ouvre la fiche de la classe. La classe complète (cycle, effectif maximal, salle…) est relue au moment du clic ; un échec dit pourquoi, sans texte technique.</summary>
    [RelayCommand]
    private async Task VoirClasseAsync(Guid classeId)
    {
        MessageEchec = null;
        var ligne = Classes.Donnees?.FirstOrDefault(c => c.ClasseId == classeId);
        if (ligne is null) return;

        ClasseApiDto? classe;
        try
        {
            classe = (await _classes.ObtenirClassesAsync(CancellationToken.None)).FirstOrDefault(c => c.Id == classeId);
        }
        catch (Exception)
        {
            MessageEchec = $"La fiche de la classe {ligne.Nom} n'a pas pu s'ouvrir. Réessayez dans un instant.";
            return;
        }

        if (classe is null)
        {
            MessageEchec = $"La classe {ligne.Nom} est introuvable sur ce poste. Elle a peut-être été supprimée : lancez une synchronisation.";
            return;
        }

        ContexteFicheClasse.Prochain = new ClasseCarte(
            classe.Id, classe.Nom, classe.Cycle, classe.TypeEnseignement, classe.Capacite, classe.Salle,
            classe.NiveauClasseId, classe.AnneeScolaireId,
            titulaireEnseignantId: null, titulaireNom: null, titulaireMatiereId: null, titulaireMatiere: null,
            effectifActuel: ligne.Effectif);
        var enseignant = _enseignant;
        ContexteFicheClasse.Origine = new OrigineNavigation(
            "enseignants-tableau-de-bord", "Tableau de bord enseignant", () => ContexteTableauDeBordEnseignant.Prochain = enseignant);
        NavigationDemandee?.Invoke(this, "classes-fiche");
    }

    /// <summary>« Traiter » (absences) et « Registre de présences » (accès rapide) — même destination, une seule commande partagée. Les écrans Présences et Notes n'acceptent pas encore de
    /// filtre d'entrée : l'élément d'attention nomme donc les classes concernées.</summary>
    [RelayCommand]
    private void AllerVersPresences() => NavigationDemandee?.Invoke(this, "presences");

    /// <summary>« Saisir » (évaluations en brouillon) et « Saisir mes notes » (accès rapide).</summary>
    [RelayCommand]
    private void AllerVersNotes() => NavigationDemandee?.Invoke(this, "notes");

    /// <summary>Un élément de « Attention requise » : ouvre l'écran voulu (« presences » ou « notes »).</summary>
    [RelayCommand]
    private void OuvrirAction(string? action)
    {
        switch (action)
        {
            case "presences":
                AllerVersPresences();
                break;
            case "notes":
                AllerVersNotes();
                break;
        }
    }
}
