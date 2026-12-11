using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using GenieSoft.Client.ViewModels.Modals;

using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Enseignants;

/// <summary>Les 3 positions du segmented control de statut, même idiome que
/// FiltreStatutEleve (Eleves/ElevesListeViewModel).</summary>
public enum FiltreStatutEnseignant { Tous, Actifs, Inactifs }

/// <summary>
/// Alimente EnseignantsListeView avec les enseignants réels de
/// l'établissement du poste (GET /api/enseignants via
/// <see cref="ServiceEnseignants"/>).
///
/// Retravaillé le 2026-09-20 (recommandation UX/UI validée) : le volet
/// latéral flottant précédent (LigneConsultee + OuvrirFicheCompleteCommand)
/// est remplacé par une vraie modale autonome (<see cref="EnseignantApercuViewModel"/>,
/// via le ModalHost) — voir son commentaire de tête. "Modifier", "Emploi du
/// temps" et "Désactiver/Réactiver" deviennent réellement fonctionnels : la
/// modale "Modifier" (PUT /api/enseignants/{id}), la navigation vers
/// l'emploi du temps réel de l'enseignant (ContexteEmploiDuTempsEnseignant),
/// et le changement de statut actif/inactif (PUT /api/enseignants/{id}/statut,
/// confirmé via ServiceModal.ConfirmerAsync).
///
/// Revue d'équipe du 2026-10-04 qui rend réels les 4 derniers éléments
/// disclosés comme inertes — tous résolus côté client uniquement, sans
/// aucun endpoint nouveau (la liste complète est déjà en mémoire,
/// offline-first), même patron qu'ElevesListeViewModel (RAPPORT.md §39.17) :
/// - Recherche (<see cref="TermeRecherche"/>) : filtre réel sur
///   nom/code/spécialité, insensible à la casse.
/// - Tri de la colonne "Enseignant" (<see cref="TrierParNomCommand"/>).
/// - Pagination réelle de <see cref="LignesAffichees"/> (20 lignes/page,
///   <see cref="PageActuelle"/>/<see cref="NombreDePages"/>).
/// - "Exporter" (barre de sélection groupée) : CSV réel des lignes cochées
///   (voir <see cref="ConstruireExportCsv"/>).
/// </summary>
public partial class EnseignantsListeViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IEnseignantRepository _serviceEnseignants;
    private readonly IStatutEnseignantRepository _serviceStatutsEnseignants;
    private readonly IServiceFicheEnseignant _serviceFiche;

    private System.Collections.Generic.IReadOnlyList<StatutEnseignantApiDto> _statutsDisponibles = [];

    public ObservableCollection<EnseignantLigne> Lignes { get; } = [];

    /// <summary>Sous-ensemble de <see cref="Lignes"/> retenu par
    /// <see cref="FiltreStatut"/> — c'est cette collection, et non
    /// <see cref="Lignes"/>, que l'ItemsSource de la ListBox lie désormais.</summary>
    public ObservableCollection<EnseignantLigne> LignesAffichees { get; } = [];

    /// <summary>Position du segmented control de statut. Recalcule
    /// <see cref="LignesAffichees"/> à chaque changement.</summary>
    [ObservableProperty]
    public partial FiltreStatutEnseignant FiltreStatut { get; set; } = FiltreStatutEnseignant.Tous;

    partial void OnFiltreStatutChanged(FiltreStatutEnseignant value)
    {
        PageActuelle = 1;
        AppliquerFiltre();
    }

    /// <summary>Taille de page de <see cref="LignesAffichees"/> (2026-10-04) :
    /// la liste complète est déjà chargée en mémoire (offline-first), paginer
    /// n'est qu'une découpe locale.</summary>
    private const int TaillePage = 20;

    /// <summary>Page courante de <see cref="LignesAffichees"/> (1-based).
    /// Recalculée/bornée par <see cref="AppliquerFiltre"/> à chaque
    /// changement de filtre/recherche/tri pour ne jamais pointer au-delà du
    /// nouveau total.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PagePrecedenteCommand))]
    [NotifyCanExecuteChangedFor(nameof(PageSuivanteCommand))]
    public partial int PageActuelle { get; set; } = 1;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PageSuivanteCommand))]
    public partial int NombreDePages { get; set; } = 1;

    /// <summary>Sens du tri de la colonne "Enseignant" (<see cref="TrierParNomCommand"/>).
    /// Seule colonne de contenu ordonnable (Statut est un indicateur, pas une
    /// donnée triable), même raisonnement qu'ElevesListeViewModel.</summary>
    [ObservableProperty]
    public partial bool TriDescendant { get; set; }

    [RelayCommand]
    private void TrierParNom()
    {
        TriDescendant = !TriDescendant;
        PageActuelle = 1;
        AppliquerFiltre();
    }

    [RelayCommand(CanExecute = nameof(PeutPagePrecedente))]
    private void PagePrecedente()
    {
        PageActuelle--;
        AppliquerFiltre();
    }

    private bool PeutPagePrecedente() => PageActuelle > 1;

    [RelayCommand(CanExecute = nameof(PeutPageSuivante))]
    private void PageSuivante()
    {
        PageActuelle++;
        AppliquerFiltre();
    }

    private bool PeutPageSuivante() => PageActuelle < NombreDePages;

    /// <summary>Filtre (statut/recherche), trie, puis pagine — reconstruit
    /// <see cref="LignesAffichees"/> (la page courante) et les textes de
    /// compteur.</summary>
    private void AppliquerFiltre()
    {
        var visibles = FiltreStatut switch
        {
            FiltreStatutEnseignant.Actifs => Lignes.Where(l => l.Actif),
            FiltreStatutEnseignant.Inactifs => Lignes.Where(l => !l.Actif),
            _ => Lignes.AsEnumerable(),
        };

        if (!string.IsNullOrWhiteSpace(TermeRecherche))
        {
            visibles = visibles.Where(l =>
                l.Nom.Contains(TermeRecherche, StringComparison.OrdinalIgnoreCase) ||
                (l.CodeEnseignant is not null && l.CodeEnseignant.Contains(TermeRecherche, StringComparison.OrdinalIgnoreCase)) ||
                (l.Specialite is not null && l.Specialite.Contains(TermeRecherche, StringComparison.OrdinalIgnoreCase)));
        }

        visibles = TriDescendant
            ? visibles.OrderByDescending(l => l.Nom, StringComparer.OrdinalIgnoreCase)
            : visibles.OrderBy(l => l.Nom, StringComparer.OrdinalIgnoreCase);

        var visiblesListe = visibles.ToList();
        var total = visiblesListe.Count;
        NombreDePages = Math.Max(1, (int)Math.Ceiling(total / (double)TaillePage));
        if (PageActuelle > NombreDePages) PageActuelle = NombreDePages;
        if (PageActuelle < 1) PageActuelle = 1;

        LignesAffichees.Clear();
        foreach (var ligne in visiblesListe.Skip((PageActuelle - 1) * TaillePage).Take(TaillePage))
            LignesAffichees.Add(ligne);

        TexteToolbar = $"{total} sur {Lignes.Count}";
        TexteAffichage = total == 0
            ? "Aucun enseignant"
            : $"Affichage de {(PageActuelle - 1) * TaillePage + 1} à {Math.Min(PageActuelle * TaillePage, total)} sur {total} enseignant(s)";
    }

    /// <summary>Ligne sélectionnée dans la ListBox (TwoWay sur
    /// ListBox.SelectedItem, EnseignantsListeView.axaml) : sélectionner une
    /// ligne ouvre la modale d'aperçu autonome (<see cref="OuvrirApercuAsync"/>),
    /// remise à null par cette même méthode une fois la modale refermée, pour
    /// qu'une resélection de la même ligne rouvre bien la modale.</summary>
    [ObservableProperty]
    public partial EnseignantLigne? LigneConsultee { get; set; }

    partial void OnLigneConsulteeChanged(EnseignantLigne? value)
    {
        if (value is not null) _ = OuvrirApercuAsync(value);
    }

    /// <summary>Ouvre la modale d'aperçu autonome (2026-09-20, remplace le
    /// volet latéral non-modal précédent). Si l'utilisateur clique "Ouvrir la
    /// fiche complète" depuis la modale (Fermer(true)), transmet l'identité
    /// via ContexteFicheEnseignant et demande la navigation — même patron que
    /// l'ancien OuvrirFicheCompleteCommand, déclenché ici après fermeture de
    /// la modale plutôt que par une commande séparée.</summary>
    private async Task OuvrirApercuAsync(EnseignantLigne ligne)
    {
        var vm = new EnseignantApercuViewModel(ligne);
        var ouvrirFiche = await ServiceModal.Instance.OuvrirAsync(vm);
        LigneConsultee = null;

        if (ouvrirFiche == true)
        {
            ContexteFicheEnseignant.Prochain = ligne;
            NavigationDemandee?.Invoke(this, "enseignants-fiche");
        }
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(AErreur))]
    public partial string? ErreurChargement { get; set; }

    /// <summary>Vrai quand le chargement est terminé et n'a pas échoué — condition d'affichage du tableau.</summary>
    public bool EstPret => !EstChargement && ErreurChargement is null;

    /// <summary>Vrai quand le chargement a échoué — condition d'affichage du message d'erreur.</summary>
    public bool AErreur => ErreurChargement is not null;

    /// <summary>Bannière de succès (2026-10-04, RAPPORT.md §42) affichée après
    /// un "Enregistrer les modifications" réussi dans la modale "Modifier" —
    /// jusqu'alors la modale se fermait silencieusement, sans aucune
    /// confirmation visible. Remise à <c>null</c> au rechargement suivant de
    /// la liste pour ne pas persister indéfiniment.</summary>
    [ObservableProperty]
    public partial string? MessageConfirmation { get; set; }

    /// <summary>Échec de la dernière action (archivage, réactivation), en français et sans détail technique (RAPPORT.md §108). Il ne passe plus par <see cref="ErreurChargement"/>, dont dépend
    /// l'affichage du tableau : un archivage raté ne doit pas remplacer toute la liste par « Impossible de charger les enseignants ».</summary>
    [ObservableProperty]
    public partial string? MessageEchec { get; set; }

    // Chaque message part aussi en notification flottante (RAPPORT §204) ; les propriétés restent pour les tests.
    private Func<Task>? _annulerArchivage;

    partial void OnMessageConfirmationChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Succes(value, _annulerArchivage); }
    partial void OnMessageEchecChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Echec(value); }

    // Les ACTIONS sont gardées par leur permission (la consultation reste ouverte à tous les rôles) : sans le droit, l'entrée du menu n'est pas proposée.
    /// <summary>« Nouvel enseignant » : droit <c>enseignant.creer</c> (2026-10-28).</summary>

    public bool PeutModifier { get; } = GardeDroits.Autorise(CodesPermission.EnseignantModifier);
    public bool PeutCreer { get; } = GardeDroits.Autorise(CodesPermission.EnseignantCreer);
    public bool VoitEmploiDuTemps { get; } = GardeDroits.Autorise(CodesPermission.CreneauEdtConsulter);
    public bool PeutChangerStatut { get; } = GardeDroits.Autorise(CodesPermission.EnseignantDesactiver);

    private ChangementStatutEnseignant? _changementStatut;

    private ChangementStatutEnseignant ChangementStatut => _changementStatut ??= new ChangementStatutEnseignant(_serviceEnseignants, _serviceFiche);

    /// <summary>Champ de recherche de la barre d'outils : filtre
    /// <see cref="LignesAffichees"/> par nom/prénom (<see cref="EnseignantLigne.Nom"/>),
    /// code enseignant ou spécialité, insensible à la casse — pas d'aller-retour
    /// Api, <see cref="Lignes"/> est déjà chargée en entier (2026-10-04, corrige
    /// l'audit : la saisie fonctionnait déjà comme un champ de texte ordinaire,
    /// mais ne filtrait jamais rien).</summary>
    [ObservableProperty]
    public partial string TermeRecherche { get; set; } = string.Empty;

    partial void OnTermeRechercheChanged(string value)
    {
        PageActuelle = 1;
        AppliquerFiltre();
    }

    /// <summary>Nombre de lignes actuellement cochées. Recalculé par
    /// <see cref="RecalculerSelection"/> à chaque changement de
    /// <see cref="EnseignantLigne.EstSelectionne"/> sur n'importe quelle ligne.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BarreSelectionVisible))]
    [NotifyPropertyChangedFor(nameof(TexteSelection))]
    public partial int NombreSelectionnes { get; set; }

    /// <summary>Visibilité de la barre de sélection groupée (enseignants.html:323,
    /// data-bulk-bar hidden au départ) : apparaît dès qu'au moins une ligne est cochée.</summary>
    public bool BarreSelectionVisible => NombreSelectionnes > 0;

    /// <summary>Texte de la barre (enseignants.html:324, bulk-bar-count).</summary>
    public string TexteSelection => $"{NombreSelectionnes} enseignant(s) sélectionné(s)";

    [ObservableProperty]
    public partial string TexteEnTete { get; set; } = "Chargement…";

    [ObservableProperty]
    public partial string TexteToolbar { get; set; } = "…";

    [ObservableProperty]
    public partial string TexteAffichage { get; set; } = string.Empty;

    /// <summary>Case "tout sélectionner" de l'en-tête (enseignants.html:107,
    /// data-select-all), même simplification qu'ElevesListeViewModel.ToutSelectionne
    /// (pas d'état indéterminé).</summary>
    public bool ToutSelectionne
    {
        get => Lignes.Count > 0 && Lignes.All(l => l.EstSelectionne);
        set
        {
            foreach (var ligne in Lignes) ligne.EstSelectionne = value;
        }
    }

    public EnseignantsListeViewModel() : this(ConteneurApplication.Fournisseur.GetRequiredService<IEnseignantRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IStatutEnseignantRepository>())
    {
    }

    public EnseignantsListeViewModel(IEnseignantRepository serviceEnseignants, IStatutEnseignantRepository serviceStatutsEnseignants, IServiceFicheEnseignant? serviceFiche = null)
    {
        _serviceEnseignants = serviceEnseignants;
        _serviceStatutsEnseignants = serviceStatutsEnseignants;
        _serviceFiche = serviceFiche ?? ConteneurApplication.Fournisseur.GetRequiredService<IServiceFicheEnseignant>();
        _ = ChargerEnseignantsAsync();
    }

    private async Task ChargerEnseignantsAsync()
    {
        EstChargement = true;
        ErreurChargement = null;
        MessageConfirmation = null;
        MessageEchec = null;
        LigneConsultee = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Vous devez être connecté pour consulter la liste des enseignants.";
            EstChargement = false;
            MettreAJourTextesCompteur();
            return;
        }

        try
        {
            var ct = CancellationToken.None;
            var tacheEnseignants = _serviceEnseignants.ObtenirEnseignantsAsync(ct);
            var tacheStatuts = _serviceStatutsEnseignants.ObtenirStatutsEnseignantsAsync(ct);
            await Task.WhenAll(tacheEnseignants, tacheStatuts);

            _statutsDisponibles = tacheStatuts.Result;

            Lignes.Clear();
            foreach (var enseignant in tacheEnseignants.Result)
            {
                var ligne = EnseignantLigne.De(enseignant);
                ligne.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(EnseignantLigne.EstSelectionne)) RecalculerSelection();
                };
                Lignes.Add(ligne);
            }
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
            MettreAJourTextesCompteur();
            OnPropertyChanged(nameof(ToutSelectionne));
            AppliquerFiltre();
        }
    }

    /// <summary>TexteToolbar/TexteAffichage ne sont PLUS calculés ici depuis
    /// le 2026-10-04 : ils dépendent désormais du total filtré/paginé,
    /// recalculé par AppliquerFiltre (toujours appelée juste après cette
    /// méthode).</summary>
    private void MettreAJourTextesCompteur()
    {
        var n = Lignes.Count;
        TexteEnTete = n switch
        {
            0 => "Aucun enseignant",
            1 => "1 enseignant",
            _ => $"{n} enseignants",
        };
    }

    private void RecalculerSelection()
    {
        NombreSelectionnes = Lignes.Count(l => l.EstSelectionne);
        OnPropertyChanged(nameof(ToutSelectionne));
    }

    /// <summary>enseignants.html:327, data-bulk-clear : décoche toutes les
    /// lignes, ce qui referme la barre par le même chemin que n'importe quel
    /// décochage individuel (RecalculerSelection, via l'abonnement posé dans
    /// ChargerEnseignantsAsync).</summary>
    [RelayCommand]
    private void AnnulerSelection()
    {
        foreach (var ligne in Lignes) ligne.EstSelectionne = false;
    }

    /// <summary>"Exporter" (barre de sélection groupée, 2026-10-04) :
    /// construit un vrai CSV des lignes cochées — même séparation
    /// ViewModel/code-behind qu'ElevesListeViewModel/ElevesListeView (le
    /// sélecteur de fichiers du système n'a rien à faire ici). Champs échappés
    /// s'ils contiennent ';'/'"'/un retour à la ligne.</summary>
    public (string NomFichier, byte[] Contenu) ConstruireExportCsv()
    {
        var selection = Lignes.Where(l => l.EstSelectionne).ToList();
        var builder = new StringBuilder();
        builder.AppendLine("Nom;Prenom;Code;Sexe;Telephone;Qualification;Specialite;Statut");
        foreach (var ligne in selection)
        {
            builder.AppendLine(string.Join(';',
                ChamperCsv(ligne.NomFamille),
                ChamperCsv(ligne.Prenom),
                ChamperCsv(ligne.CodeEnseignant ?? string.Empty),
                ChamperCsv(ligne.Sexe ?? string.Empty),
                ChamperCsv(ligne.Telephone ?? string.Empty),
                ChamperCsv(ligne.Qualification ?? string.Empty),
                ChamperCsv(ligne.Specialite ?? string.Empty),
                ligne.StatutLibelle));
        }

        var nomFichier = $"enseignants-{DateTime.Today:yyyy-MM-dd}.csv";
        return (nomFichier, Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(builder.ToString())).ToArray());
    }

    private static string ChamperCsv(string valeur) => Utilitaires.ChampCsv.Ecrire(valeur);

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    [RelayCommand]
    private void NaviguerVersNouvelEnseignant() => NavigationDemandee?.Invoke(this, "enseignants-nouveau");

    /// <summary>"Modifier" (menu "…" de chaque ligne) : ouvre la modale
    /// "Modifier un enseignant" (voir ModifierEnseignantViewModel) et
    /// recharge la liste si elle a été enregistrée. Affiche une bannière de
    /// succès nommant l'enseignant (2026-10-04, RAPPORT.md §42) — jusqu'alors
    /// la liste se rechargeait silencieusement, sans aucune confirmation
    /// visible de la réussite de l'opération.</summary>
    [RelayCommand]
    private async Task ModifierEnseignantAsync(EnseignantLigne ligne)
    {
        if (!PeutModifier)
        {
            MessageConfirmation = null;
            MessageEchec = GardeDroits.MessageRefus("modifier un enseignant");
            return;
        }

        var vm = new ModifierEnseignantViewModel(
            ligne, _statutsDisponibles, _serviceEnseignants,
            ConteneurApplication.Fournisseur.GetRequiredService<IMatiereRepository>());
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        if (enregistre == true)
        {
            var nomComplet = ligne.Nom;
            await ChargerEnseignantsAsync();
            MessageConfirmation = $"{nomComplet} a été modifié avec succès.";
        }
    }

    /// <summary>"Emploi du temps" (menu "…" de chaque ligne) : navigue vers
    /// l'emploi du temps réel de cet enseignant.</summary>
    [RelayCommand]
    private void VoirEmploiDuTemps(EnseignantLigne ligne)
    {
        ContexteEmploiDuTempsEnseignant.Prochain = (ligne.Id, ligne.Nom);
        NavigationDemandee?.Invoke(this, "enseignants-emploi-du-temps");
    }

    /// <summary>"Archiver" / "Réactiver" (menu « … » de chaque ligne) : la MÊME implémentation que la Fiche Enseignant (<see cref="ChangementStatutEnseignant"/>) — droit, constats annoncés
    /// avant l'archivage, journal d'audit, message de succès ou d'échec. Le rechargement de la liste se fait APRÈS : un échec de relecture ne se fait plus passer pour un échec d'archivage.</summary>
    [RelayCommand]
    private async Task BasculerActifAsync(EnseignantLigne ligne)
    {
        MessageConfirmation = null;
        MessageEchec = null;

        var archivage = ligne.Actif;
        var resultat = archivage ? await ChangementStatut.ArchiverAsync(ligne) : await ChangementStatut.ReactiverAsync(ligne);
        switch (resultat.Issue)
        {
            case IssueChangementStatut.Reussi:
                await ChargerEnseignantsAsync();
                // « Annuler » 8 s après un archivage (§206) : réactivation directe, sans nouvelle confirmation.
                _annulerArchivage = archivage ? () => AnnulerArchivageAsync(ligne) : null;
                MessageConfirmation = resultat.Message;
                _annulerArchivage = null;
                break;
            case IssueChangementStatut.Echec:
                MessageEchec = resultat.Message;
                break;
        }
    }

    private async Task AnnulerArchivageAsync(EnseignantLigne ligne)
    {
        var resultat = await ChangementStatut.ReactiverAsync(ligne);
        if (resultat.Issue != IssueChangementStatut.Reussi) throw new GenieSoft.Domain.Exceptions.DomainException(resultat.Message ?? "La réactivation n'a pas abouti.");
        await ChargerEnseignantsAsync();
    }
}
