using System;
using System.Collections.Generic;
using System.Linq;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels;

/// <summary>Onglet actif de l'écran — Conflits (JournalConflit, serveur) ou
/// Quarantaine (ChangementSortant, local uniquement). Deux sources de
/// données disjointes, chacune avec son propre état de chargement/erreur :
/// un échec sur l'une n'affecte jamais l'autre.</summary>
public enum OngletAnomalies { Conflits, Quarantaine }

/// <summary>
/// Alimente AnomaliesSynchronisationView : la visibilité des conflits de
/// synchronisation (JournalConflit, GET/POST api/journaux-conflit) — nouvel
/// écran, coquille jamais construite avant ce lot (voir
/// docs/superpowers/specs/2026-09-24-anomalies-synchronisation-design.md).
/// Depuis RAPPORT.md §32 : V2, la Quarantaine (ChangementSortant, local
/// uniquement, jamais synchronisée elle-même) rejoint l'écran comme second
/// onglet — LocalChangementSortantRepository livré, plus hors périmètre.
/// Visibilité seule en V2 (aucune action Reprendre/Purger sur une ligne de
/// quarantaine — décision de portée actée en §8.3, ce serait un chantier
/// séparé côté moteur de synchro). Écran sidebar direct (groupe "Système"),
/// sans navigation paramétrée entrante — même patron double
/// constructeur/chargement asynchrone au constructeur que
/// TableauDeBordEnseignantViewModel. Le changement de filtre Conflits
/// redemande à l'Api (le paramètre ?statut= existe précisément pour ça)
/// plutôt que de filtrer localement une liste déjà chargée ; la Quarantaine,
/// elle, n'a pas de filtre (liste unique, généralement courte).
/// </summary>
public partial class AnomaliesSynchronisationViewModel : ViewModelBase
{
    private readonly IJournalConflitRepository _serviceJournauxConflit;
    private readonly IChangementsSortantsRepository _serviceChangementsSortants;
    private readonly IServiceLibellesEnregistrements _libelles;

    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } =
    [
        new("Système", false),
        new("Anomalies de synchronisation", true),
    ];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstOngletConflits))]
    [NotifyPropertyChangedFor(nameof(EstOngletQuarantaine))]
    public partial OngletAnomalies OngletActif { get; set; } = OngletAnomalies.Conflits;

    public bool EstOngletConflits => OngletActif == OngletAnomalies.Conflits;
    public bool EstOngletQuarantaine => OngletActif == OngletAnomalies.Quarantaine;

    public ObservableCollection<AnomalieConflitLigne> Lignes { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(EstVide))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(EstVide))]
    public partial string? ErreurChargement { get; set; }

    public bool EstPret => !EstChargement && ErreurChargement is null;
    public bool EstVide => EstPret && Lignes.Count == 0;

    /// <summary>Message d'échec de la dernière action Résoudre/Ignorer —
    /// distinct d'<see cref="ErreurChargement"/> pour qu'un échec d'action ne
    /// masque jamais la liste déjà affichée.</summary>
    [ObservableProperty]
    public partial string? ErreurAction { get; set; }

    /// <summary>Confirmation différenciée après un Résoudre/Ignorer réussi —
    /// sans elle, un clic qui réussit ne produit qu'un changement de badge
    /// dans une longue liste, facile à manquer (RAPPORT.md §77).</summary>
    [ObservableProperty]
    public partial string? MessageSuccesAction { get; set; }

    [ObservableProperty]
    public partial FiltreStatutConflit FiltreStatut { get; set; } = FiltreStatutConflit.Tous;

    public ObservableCollection<AnomalieQuarantaineLigne> LignesQuarantaine { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstQuarantainePrete))]
    [NotifyPropertyChangedFor(nameof(EstQuarantaineVide))]
    public partial bool EstChargementQuarantaine { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstQuarantainePrete))]
    [NotifyPropertyChangedFor(nameof(EstQuarantaineVide))]
    public partial string? ErreurQuarantaine { get; set; }

    public bool EstQuarantainePrete => !EstChargementQuarantaine && ErreurQuarantaine is null;
    public bool EstQuarantaineVide => EstQuarantainePrete && LignesQuarantaine.Count == 0;

    public AnomaliesSynchronisationViewModel()
        : this(new ServiceJournauxConflit(), new ServiceChangementsSortantsLocal(), new ServiceLibellesEnregistrementsLocal())
    {
    }

    public AnomaliesSynchronisationViewModel(
        IJournalConflitRepository serviceJournauxConflit,
        IChangementsSortantsRepository serviceChangementsSortants,
        IServiceLibellesEnregistrements libelles)
    {
        _serviceJournauxConflit = serviceJournauxConflit;
        _serviceChangementsSortants = serviceChangementsSortants;
        _libelles = libelles;

        _ = ChargerConflitsAsync();
        _ = ChargerQuarantaineAsync();
    }

    partial void OnFiltreStatutChanged(FiltreStatutConflit value) => _ = ChargerConflitsAsync();

    private async Task ChargerConflitsAsync()
    {
        EstChargement = true;
        ErreurChargement = null;
        ErreurAction = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Vous devez être connecté pour consulter les anomalies de synchronisation.";
            EstChargement = false;
            return;
        }

        try
        {
            var filtreApi = VersFiltreApi(FiltreStatut);
            var conflits = await _serviceJournauxConflit.ObtenirConflitsAsync(filtreApi, CancellationToken.None);
            var noms = await NomsAsync(conflits.Select(c => (c.NomTable, c.EnregistrementId)));
            Lignes.Clear();
            foreach (var conflit in conflits) Lignes.Add(Projeter(conflit, noms));
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurChargement = "Serveur injoignable — les conflits ne peuvent pas être consultés hors connexion.";
            Lignes.Clear();
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurChargement = ex.Message;
            Lignes.Clear();
        }
        catch (DomainException ex)
        {
            ErreurChargement = ex.Message;
            Lignes.Clear();
        }
        catch (Exception ex)
        {
            ErreurChargement = TraducteurErreurs.VersMessageHumain(ex);
            Lignes.Clear();
        }
        finally
        {
            EstChargement = false;
        }
    }

    private async Task ChargerQuarantaineAsync()
    {
        EstChargementQuarantaine = true;
        ErreurQuarantaine = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurQuarantaine = "Vous devez être connecté pour consulter la quarantaine.";
            EstChargementQuarantaine = false;
            return;
        }

        try
        {
            var elements = await _serviceChangementsSortants.ObtenirEnQuarantaineAsync(CancellationToken.None);
            var noms = await NomsAsync(elements.Select(e => (e.NomTable, e.EnregistrementId)));
            LignesQuarantaine.Clear();
            foreach (var element in elements) LignesQuarantaine.Add(Projeter(element, noms));
        }
        catch (Exception ex)
        {
            // Source purement locale (SQLite) : pas de distinction
            // réseau/API à faire ici, TraducteurErreurs couvre déjà tous les
            // cas (RAPPORT.md §31).
            ErreurQuarantaine = TraducteurErreurs.VersMessageHumain(ex);
            LignesQuarantaine.Clear();
        }
        finally
        {
            EstChargementQuarantaine = false;
        }
    }

    /// <summary>§225 : le nom de l'élève ou de l'enregistrement, lu sur ce poste. Si la lecture échoue, les identifiants restent : la
    /// liste s'affiche quand même.</summary>
    private async Task<IReadOnlyDictionary<Guid, string>> NomsAsync(IEnumerable<(string Table, Guid Id)> enregistrements)
    {
        try { return await _libelles.ResoudreAsync(enregistrements.ToList(), CancellationToken.None); }
        catch (Exception) { return new Dictionary<Guid, string>(); }
    }

    /// <summary>Un GUID brut n'a aucun sens pour la personne qui lit cet écran (RAPPORT.md §77) : le nom lu sur le poste (§225), sinon
    /// une version courte de l'identifiant. L'infobulle de la colonne "Enregistrement" donne le nom en entier puis l'identifiant complet.</summary>
    private static (string Affiche, string Infobulle) Enregistrement(Guid id, IReadOnlyDictionary<Guid, string> noms) =>
        noms.TryGetValue(id, out var nom) ? (nom, $"{nom}\n{id}") : (id.ToString()[..8] + "…", id.ToString());

    private static AnomalieQuarantaineLigne Projeter(ElementQuarantaineDto dto, IReadOnlyDictionary<Guid, string> noms)
    {
        var (affiche, infobulle) = Enregistrement(dto.EnregistrementId, noms);
        return new(
            dto.Id, LibellesTablesConflit.ObtenirLibelle(dto.NomTable), affiche, infobulle,
            dto.TypeOperation == "Creation" ? "Création" : "Modification", FormaterDate(dto.DateEnregistrement),
            dto.NbTentatives, dto.DerniereErreur ?? "—",
            dto.DateQuarantaine is { } dateQuarantaine ? FormaterDate(dateQuarantaine) : "—");
    }

    private static StatutConflitApi? VersFiltreApi(FiltreStatutConflit filtre) => filtre switch
    {
        FiltreStatutConflit.Detecte => StatutConflitApi.Detecte,
        FiltreStatutConflit.EnAnalyse => StatutConflitApi.EnAnalyse,
        FiltreStatutConflit.Resolu => StatutConflitApi.Resolu,
        FiltreStatutConflit.Ignore => StatutConflitApi.Ignore,
        _ => null,
    };

    private static AnomalieConflitLigne Projeter(JournalConflitApiDto dto, IReadOnlyDictionary<Guid, string> noms)
    {
        var (affiche, infobulle) = Enregistrement(dto.EnregistrementId, noms);
        return new(dto.Id, LibellesTablesConflit.ObtenirLibelle(dto.NomTable), affiche, infobulle,
            dto.Statut, FormaterDate(dto.DetecteLe), dto.ResoluLe is { } resoluLe ? FormaterDate(resoluLe) : null);
    }

    private static string FormaterDate(DateTime date)
    {
        var local = date.ToLocalTime();
        var aujourdHui = DateTime.Today;
        if (local.Date == aujourdHui) return $"Aujourd'hui, {local:HH:mm}";
        if (local.Date == aujourdHui.AddDays(-1)) return $"Hier, {local:HH:mm}";
        return local.ToString("dd/MM/yyyy HH:mm");
    }

    /// <summary>"Résoudre" d'une ligne encore actionnable (Détecté/En
    /// analyse) — voir AnomalieConflitLigne.ActionsVisibles.</summary>
    [RelayCommand]
    private Task Resoudre(AnomalieConflitLigne ligne) =>
        ChangerStatutAsync(ligne, StatutConflitApi.Resolu, "Conflit marqué comme résolu.");

    /// <summary>"Ignorer" d'une ligne encore actionnable.</summary>
    [RelayCommand]
    private Task Ignorer(AnomalieConflitLigne ligne) =>
        ChangerStatutAsync(ligne, StatutConflitApi.Ignore, "Conflit ignoré.");

    // ---------- Travail 7c : renvoyer une saisie en quarantaine ----------

    /// <summary>Réservé à l'administrateur : renvoyer sans corriger la cause ne ferait que la remettre en quarantaine.</summary>
    public bool PeutRenvoyer { get; } = GardeDroits.Autorise(CodesPermission.EtablissementModifier);

    public const string MessageEchecRenvoi = "Le renvoi n'a pas pu se faire. Les saisies restent en quarantaine, rien n'est perdu : réessayez dans un instant.";

    [ObservableProperty]
    public partial string? MessageQuarantaine { get; set; }

    [ObservableProperty]
    public partial string? ErreurRenvoi { get; set; }

    [RelayCommand]
    private Task Renvoyer(AnomalieQuarantaineLigne ligne) => RenvoyerAsync([ligne.Id]);

    [RelayCommand]
    private Task ToutRenvoyer() => RenvoyerAsync(LignesQuarantaine.Select(l => l.Id).ToList());

    private async Task RenvoyerAsync(IReadOnlyCollection<Guid> ids)
    {
        if (!PeutRenvoyer || ids.Count == 0) return;
        MessageQuarantaine = null;
        ErreurRenvoi = null;
        try
        {
            var nombre = await _serviceChangementsSortants.RenvoyerAsync(ids, CancellationToken.None);
            MessageQuarantaine = nombre switch
            {
                0 => "Ces saisies étaient déjà reparties : rien à renvoyer.",
                1 => "1 saisie renvoyée : elle partira à la prochaine synchronisation.",
                _ => $"{nombre} saisies renvoyées : elles partiront à la prochaine synchronisation.",
            };
            await ChargerQuarantaineAsync();
        }
        catch (Exception)
        {
            ErreurRenvoi = MessageEchecRenvoi;
        }
    }

    private async Task ChangerStatutAsync(AnomalieConflitLigne ligne, StatutConflitApi nouveauStatut, string messageSucces)
    {
        ligne.EstEnCours = true;
        ErreurAction = null;
        MessageSuccesAction = null;
        try
        {
            await _serviceJournauxConflit.ChangerStatutAsync(ligne.Id, nouveauStatut, CancellationToken.None);
            ligne.Statut = nouveauStatut;
            ligne.ResoluLeAffiche = FormaterDate(DateTime.UtcNow);
            MessageSuccesAction = messageSucces;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurAction = "Serveur injoignable — l'action n'a pas pu être enregistrée.";
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurAction = ex.Message;
        }
        catch (DomainException ex)
        {
            ErreurAction = ex.Message;
        }
        catch (Exception ex)
        {
            ErreurAction = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            ligne.EstEnCours = false;
        }
    }
}
