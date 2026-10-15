using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.JournalAudit;

/// <summary>Un choix d'une liste de filtre (période, utilisateur, module, action) : <see cref="Valeur"/> est ce que le service reçoit (null = « tous »), <see cref="Libelle"/> ce que l'utilisateur lit.</summary>
public sealed record ChoixFiltreJournal(string? Valeur, string Libelle);

/// <summary>Une pastille de filtre actif : la croix la retire (<see cref="Cle"/> dit lequel : « texte », « periode », « utilisateur », « module », « action »).</summary>
public sealed record FiltreActifJournal(string Cle, string Libelle);

/// <summary>
/// Alimente JournalAuditView — refondu le 2026-10-15 (RAPPORT.md §102, lot 1C). Avant : une recherche liée à rien, un bouton « Filtrer » sans commande, trois pastilles figées dont
/// « 7 derniers jours » (faux : tout le journal était chargé), trois compteurs contradictoires (6, 9 et 9 pour 6 entrées), un tri décoratif, des codes bruts, aucun état de chargement
/// ni état vide, tout chargé en mémoire, aucun contrôle de droit, aucun retour. Maintenant : recherche et filtres RÉELS (période, auteur, module, action) appliqués par la base, tri réel,
/// pagination en base (50 par page), un seul compteur exact, états chargement / vide / erreur / accès refusé, et un retour vers l'onglet Compte et sécurité.
/// Écran toujours STRICTEMENT en lecture seule (UC-016 : ni exporter, ni modifier, même pour les administrateurs).
/// </summary>
public partial class JournalAuditViewModel : ViewModelBase, IDemandeNavigation
{
    /// <summary>Nombre d'entrées par page.</summary>
    public const int TaillePage = 50;

    public const string MessageNonConnecte = "Vous devez être connecté pour consulter le journal d'audit.";

    public const string MessageEchecChargement = "Le journal n'a pas pu être chargé. Vos données restent sur ce poste ; réessayez.";

    private static readonly TimeSpan DelaiAvantRecherche = TimeSpan.FromMilliseconds(350);

    private readonly IJournalAuditRepository _serviceJournalAudit;
    private CancellationTokenSource? _rechercheEnAttente;
    private int _generation;
    private bool _initialisation;

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } =
    [
        new("Paramètres", false),
        new("Journal d'audit", true),
    ];

    public ObservableCollection<EntreeJournalLigne> Entrees { get; } = [];

    public ObservableCollection<ChoixFiltreJournal> ChoixPeriodes { get; } =
    [
        new(null, "Toutes les dates"),
        new("aujourdhui", "Aujourd'hui"),
        new("7j", "7 derniers jours"),
        new("30j", "30 derniers jours"),
    ];

    public ObservableCollection<ChoixFiltreJournal> ChoixAuteurs { get; } = [new(null, "Tous les utilisateurs")];

    public ObservableCollection<ChoixFiltreJournal> ChoixModules { get; } = [new(null, "Tous les modules")];

    public ObservableCollection<ChoixFiltreJournal> ChoixActions { get; } = [new(null, "Toutes les actions")];

    public ObservableCollection<FiltreActifJournal> FiltresActifs { get; } = [];

    // ---------- États ----------

    [ObservableProperty]
    public partial bool EstChargement { get; set; } = true;

    /// <summary>Le chargement a échoué : la vue montre le message et « Réessayer », jamais un tableau vide qui laisserait croire que le journal l'est.</summary>
    [ObservableProperty]
    public partial string? ErreurChargement { get; set; }

    /// <summary>L'utilisateur n'a pas le droit de consulter le journal (ou n'est pas connecté) : <see cref="MessageAcces"/> dit pourquoi, rien n'est chargé.</summary>
    [ObservableProperty]
    public partial bool AccesRefuse { get; set; }

    [ObservableProperty]
    public partial string? MessageAcces { get; set; }

    /// <summary>Le chargement a réussi et aucune entrée ne correspond (ou le journal est vide).</summary>
    [ObservableProperty]
    public partial bool EstVide { get; set; }

    /// <summary>Au moins un critère restreint la lecture : un résultat vide se dit alors « aucune entrée ne correspond », pas « le journal est vide ».</summary>
    [ObservableProperty]
    public partial bool ARestreint { get; set; }

    /// <summary>Vrai sur un écran étroit : une carte par entrée au lieu du tableau (posé par le code-behind de la vue d'après sa largeur réelle).</summary>
    [ObservableProperty]
    public partial bool EstCompact { get; set; }

    [ObservableProperty]
    public partial int Total { get; set; }

    [ObservableProperty]
    public partial int PageCourante { get; set; } = 1;

    [ObservableProperty]
    public partial int TotalPages { get; set; } = 1;

    // ---------- Recherche, filtres, tri ----------

    [ObservableProperty]
    public partial string TermeRecherche { get; set; } = string.Empty;

    [ObservableProperty]
    public partial ChoixFiltreJournal? PeriodeChoisie { get; set; }

    [ObservableProperty]
    public partial ChoixFiltreJournal? AuteurChoisi { get; set; }

    [ObservableProperty]
    public partial ChoixFiltreJournal? ModuleChoisi { get; set; }

    [ObservableProperty]
    public partial ChoixFiltreJournal? ActionChoisie { get; set; }

    /// <summary>« date-desc » (défaut), « date-asc » ou « utilisateur ».</summary>
    [ObservableProperty]
    public partial string TriCle { get; set; } = "date-desc";

    public bool TriEstDateDecroissante => TriCle == "date-desc";

    public bool TriEstDateCroissante => TriCle == "date-asc";

    public bool TriEstUtilisateur => TriCle == "utilisateur";

    // ---------- Valeurs dérivées ----------

    public bool AfficherTableau => !EstCompact;

    public bool AfficherContenu => !AccesRefuse && ErreurChargement is null;

    public bool AUneErreur => ErreurChargement is not null;

    public bool AFiltresActifs => FiltresActifs.Count > 0;

    public bool AfficherPagination => TotalPages > 1;

    public bool PeutPagePrecedente => PageCourante > 1 && !EstChargement;

    public bool PeutPageSuivante => PageCourante < TotalPages && !EstChargement;

    /// <summary>Le seul compteur de l'écran : « 6 entrées » (il y en avait trois, dont deux codés en dur).</summary>
    public string LibelleTotal => Total == 1 ? "1 entrée" : $"{Total} entrées";

    /// <summary>« 1–50 sur 312 entrées » ; vide : « Aucune entrée pour le moment. » ou « Aucune entrée ne correspond à ces critères. ».</summary>
    public string ResumeResultats
    {
        get
        {
            if (Total == 0)
            {
                return ARestreint ? "Aucune entrée ne correspond à ces critères." : "Aucune entrée pour le moment.";
            }

            var debut = ((PageCourante - 1) * TaillePage) + 1;
            var fin = Math.Min(PageCourante * TaillePage, Total);
            return $"{debut}–{fin} sur {LibelleTotal}";
        }
    }

    public string MessageVide => ARestreint
        ? "Aucune entrée ne correspond à ces critères. Élargissez la période ou retirez un filtre."
        : "Le journal est vide : rien n'a encore été enregistré sur cet établissement.";

    private void NotifierDerives()
    {
        OnPropertyChanged(nameof(AfficherTableau));
        OnPropertyChanged(nameof(AfficherContenu));
        OnPropertyChanged(nameof(AUneErreur));
        OnPropertyChanged(nameof(AFiltresActifs));
        OnPropertyChanged(nameof(AfficherPagination));
        OnPropertyChanged(nameof(PeutPagePrecedente));
        OnPropertyChanged(nameof(PeutPageSuivante));
        OnPropertyChanged(nameof(LibelleTotal));
        OnPropertyChanged(nameof(ResumeResultats));
        OnPropertyChanged(nameof(MessageVide));
        PagePrecedenteCommand.NotifyCanExecuteChanged();
        PageSuivanteCommand.NotifyCanExecuteChanged();
    }

    partial void OnEstCompactChanged(bool value) => OnPropertyChanged(nameof(AfficherTableau));

    partial void OnEstChargementChanged(bool value) => NotifierDerives();

    partial void OnErreurChargementChanged(string? value) => NotifierDerives();

    partial void OnAccesRefuseChanged(bool value) => NotifierDerives();

    partial void OnTotalChanged(int value) => NotifierDerives();

    partial void OnPageCouranteChanged(int value) => NotifierDerives();

    partial void OnTotalPagesChanged(int value) => NotifierDerives();

    partial void OnARestreintChanged(bool value) => NotifierDerives();

    partial void OnTriCleChanged(string value)
    {
        OnPropertyChanged(nameof(TriEstDateDecroissante));
        OnPropertyChanged(nameof(TriEstDateCroissante));
        OnPropertyChanged(nameof(TriEstUtilisateur));
    }

    partial void OnPeriodeChoisieChanged(ChoixFiltreJournal? value) => SurChangementFiltre();

    partial void OnAuteurChoisiChanged(ChoixFiltreJournal? value) => SurChangementFiltre();

    partial void OnModuleChoisiChanged(ChoixFiltreJournal? value) => SurChangementFiltre();

    partial void OnActionChoisieChanged(ChoixFiltreJournal? value) => SurChangementFiltre();

    /// <summary>La recherche libre part après une courte pause dans la frappe : une lecture par touche enfoncée rendrait la saisie hachée.</summary>
    partial void OnTermeRechercheChanged(string value)
    {
        if (_initialisation)
        {
            return;
        }

        _rechercheEnAttente?.Cancel();
        _rechercheEnAttente = new CancellationTokenSource();
        _ = RechercherApresPauseAsync(_rechercheEnAttente.Token);
    }

    private async Task RechercherApresPauseAsync(CancellationToken jeton)
    {
        try
        {
            await Task.Delay(DelaiAvantRecherche, jeton);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        PageCourante = 1;
        await ChargerPageAsync();
    }

    private void SurChangementFiltre()
    {
        if (_initialisation)
        {
            return;
        }

        PageCourante = 1;
        _ = ChargerPageAsync();
    }

    // ---------- Construction ----------

    public JournalAuditViewModel() : this(ConteneurApplication.Fournisseur.GetRequiredService<IJournalAuditRepository>())
    {
    }

    public JournalAuditViewModel(IJournalAuditRepository serviceJournalAudit)
    {
        _serviceJournalAudit = serviceJournalAudit;

        _initialisation = true;
        PeriodeChoisie = ChoixPeriodes[0];
        AuteurChoisi = ChoixAuteurs[0];
        ModuleChoisi = ChoixModules[0];
        ActionChoisie = ChoixActions[0];
        _initialisation = false;

        _ = InitialiserAsync();
    }

    /// <summary>Premier affichage : session, droit, puis les listes de filtres et la première page.</summary>
    public async Task InitialiserAsync()
    {
        EstChargement = true;
        ErreurChargement = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            Refuser(MessageNonConnecte);
            return;
        }

        if (!GardeDroits.Autorise(CodesPermission.JournalAuditConsulter))
        {
            Refuser(ServiceJournalAuditLocal.MessageRefus);
            return;
        }

        AccesRefuse = false;
        MessageAcces = null;

        try
        {
            await ChargerOptionsAsync();
        }
        catch (Exception ex)
        {
            Echouer(ex);
            return;
        }

        await ChargerPageAsync();
    }

    private void Refuser(string message)
    {
        MessageAcces = message;
        AccesRefuse = true;
        EstChargement = false;
    }

    private void Echouer(Exception ex)
    {
        ErreurChargement = ex switch
        {
            DomainException or AppelApiEchoueException => ex.Message,
            _ => MessageEchecChargement,
        };
        EstChargement = false;
    }

    /// <summary>Les listes de filtres ne proposent que ce que le journal contient : un filtre qui mène à coup sûr à une liste vide serait un piège.</summary>
    private async Task ChargerOptionsAsync()
    {
        var options = await _serviceJournalAudit.ObtenirOptionsFiltreAsync(CancellationToken.None);

        _initialisation = true;
        try
        {
            Remplir(ChoixAuteurs, "Tous les utilisateurs", options.Auteurs.Select(a => new ChoixFiltreJournal(a.Id.ToString(), a.Nom)), AuteurChoisi?.Valeur, c => AuteurChoisi = c);
            Remplir(ChoixModules, "Tous les modules", options.Modules.Select(m => new ChoixFiltreJournal(m, LibellesAudit.Module(m))).OrderBy(c => c.Libelle, StringComparer.CurrentCultureIgnoreCase), ModuleChoisi?.Valeur, c => ModuleChoisi = c);
            Remplir(ChoixActions, "Toutes les actions", options.Actions.Select(a => new ChoixFiltreJournal(a, LibellesAudit.Action(a).Libelle)).OrderBy(c => c.Libelle, StringComparer.CurrentCultureIgnoreCase), ActionChoisie?.Valeur, c => ActionChoisie = c);
        }
        finally
        {
            _initialisation = false;
        }
    }

    private static void Remplir(ObservableCollection<ChoixFiltreJournal> cible, string libelleTous, IEnumerable<ChoixFiltreJournal> choix, string? valeurAConserver, Action<ChoixFiltreJournal> choisir)
    {
        cible.Clear();
        cible.Add(new ChoixFiltreJournal(null, libelleTous));
        foreach (var c in choix)
        {
            cible.Add(c);
        }

        choisir(cible.FirstOrDefault(c => c.Valeur == valeurAConserver) ?? cible[0]);
    }

    // ---------- Lecture ----------

    private FiltreJournal ConstruireFiltre()
    {
        DateTime? debut = PeriodeChoisie?.Valeur switch
        {
            "aujourdhui" => DateTime.Today,
            "7j" => DateTime.Today.AddDays(-6),
            "30j" => DateTime.Today.AddDays(-29),
            _ => null,
        };

        return new FiltreJournal(
            Texte: string.IsNullOrWhiteSpace(TermeRecherche) ? null : TermeRecherche.Trim(),
            UtilisateurId: Guid.TryParse(AuteurChoisi?.Valeur, out var auteur) ? auteur : null,
            Module: ModuleChoisi?.Valeur,
            Action: ActionChoisie?.Valeur,
            DebutUtc: debut?.ToUniversalTime(),
            PlusRecentDabord: TriCle != "date-asc",
            TriParUtilisateur: TriCle == "utilisateur");
    }

    /// <summary>Lit la page demandée. Si une lecture plus récente a démarré entre-temps (frappe, changement de filtre), le résultat de celle-ci est ignoré : jamais un résultat périmé à l'écran.</summary>
    private async Task ChargerPageAsync()
    {
        var generation = ++_generation;
        EstChargement = true;
        ErreurChargement = null;

        try
        {
            var filtre = ConstruireFiltre();
            var page = await _serviceJournalAudit.ObtenirPageAsync(filtre, PageCourante, TaillePage, CancellationToken.None);
            if (generation != _generation)
            {
                return;
            }

            var maintenant = DateTime.Now;
            Entrees.Clear();
            foreach (var entree in page.Entrees)
            {
                Entrees.Add(EntreeJournalLigne.Depuis(entree, maintenant));
            }

            Total = page.Total;
            TotalPages = page.TotalPages;
            PageCourante = page.Page;
            ARestreint = filtre.ARestreint;
            EstVide = page.Total == 0;
            MettreAJourFiltresActifs();
        }
        catch (Exception ex)
        {
            if (generation == _generation)
            {
                Entrees.Clear();
                EstVide = false;
                Echouer(ex);
            }

            return;
        }

        if (generation == _generation)
        {
            EstChargement = false;
        }
    }

    private void MettreAJourFiltresActifs()
    {
        FiltresActifs.Clear();
        if (!string.IsNullOrWhiteSpace(TermeRecherche))
        {
            FiltresActifs.Add(new FiltreActifJournal("texte", $"Recherche : « {TermeRecherche.Trim()} »"));
        }

        if (PeriodeChoisie?.Valeur is not null)
        {
            FiltresActifs.Add(new FiltreActifJournal("periode", $"Période : {PeriodeChoisie.Libelle}"));
        }

        if (AuteurChoisi?.Valeur is not null)
        {
            FiltresActifs.Add(new FiltreActifJournal("utilisateur", $"Utilisateur : {AuteurChoisi.Libelle}"));
        }

        if (ModuleChoisi?.Valeur is not null)
        {
            FiltresActifs.Add(new FiltreActifJournal("module", $"Module : {ModuleChoisi.Libelle}"));
        }

        if (ActionChoisie?.Valeur is not null)
        {
            FiltresActifs.Add(new FiltreActifJournal("action", $"Action : {ActionChoisie.Libelle}"));
        }

        OnPropertyChanged(nameof(AFiltresActifs));
    }

    // ---------- Commandes ----------

    [RelayCommand(CanExecute = nameof(PeutPagePrecedente))]
    private async Task PagePrecedenteAsync()
    {
        PageCourante--;
        await ChargerPageAsync();
    }

    [RelayCommand(CanExecute = nameof(PeutPageSuivante))]
    private async Task PageSuivanteAsync()
    {
        PageCourante++;
        await ChargerPageAsync();
    }

    /// <summary>Un premier clic trie du plus récent au plus ancien ; un second inverse l'ordre.</summary>
    [RelayCommand]
    private Task TrierParDateAsync()
    {
        TriCle = TriCle == "date-desc" ? "date-asc" : "date-desc";
        PageCourante = 1;
        return ChargerPageAsync();
    }

    [RelayCommand]
    private Task TrierParUtilisateurAsync()
    {
        TriCle = "utilisateur";
        PageCourante = 1;
        return ChargerPageAsync();
    }

    [RelayCommand]
    private Task ReinitialiserFiltresAsync()
    {
        _rechercheEnAttente?.Cancel();
        _initialisation = true;
        try
        {
            TermeRecherche = string.Empty;
            PeriodeChoisie = ChoixPeriodes[0];
            AuteurChoisi = ChoixAuteurs[0];
            ModuleChoisi = ChoixModules[0];
            ActionChoisie = ChoixActions[0];
        }
        finally
        {
            _initialisation = false;
        }

        PageCourante = 1;
        return ChargerPageAsync();
    }

    /// <summary>La croix d'une pastille : retire CE filtre-là et relit.</summary>
    [RelayCommand]
    private Task RetirerFiltreAsync(string? cle)
    {
        _rechercheEnAttente?.Cancel();
        _initialisation = true;
        try
        {
            switch (cle)
            {
                case "texte": TermeRecherche = string.Empty; break;
                case "periode": PeriodeChoisie = ChoixPeriodes[0]; break;
                case "utilisateur": AuteurChoisi = ChoixAuteurs[0]; break;
                case "module": ModuleChoisi = ChoixModules[0]; break;
                case "action": ActionChoisie = ChoixActions[0]; break;
            }
        }
        finally
        {
            _initialisation = false;
        }

        PageCourante = 1;
        return ChargerPageAsync();
    }

    /// <summary>« Réessayer » après un échec de chargement : reprend depuis le début (droit, listes de filtres, première page).</summary>
    [RelayCommand]
    private Task ReessayerAsync() => InitialiserAsync();

    /// <summary>Le fil d'Ariane et le bouton « Retour » rouvrent l'onglet Compte et sécurité d'où l'on vient (<see cref="ContexteParametres.OngletInitial"/>).</summary>
    [RelayCommand]
    private void Retour()
    {
        ContexteParametres.OngletInitial = "securite";
        NavigationDemandee?.Invoke(this, "parametres");
    }
}
