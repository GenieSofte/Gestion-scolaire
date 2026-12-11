using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Domain.Exceptions;

using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Utilisateurs;

/// <summary>Les 3 positions du segmented control de statut, même idiome que
/// FiltreStatutEnseignant (Enseignants/EnseignantsListeViewModel).</summary>
public enum FiltreStatutUtilisateur { Tous, Actifs, Inactifs }

/// <summary>
/// Alimente UtilisateursListeView avec les utilisateurs réels de
/// l'établissement du poste (GET /api/utilisateurs via
/// <see cref="ServiceUtilisateurs"/>).
///
/// Réécriture du 2026-10-06 (audit équipe pluridisciplinaire, RAPPORT.md
/// §62) : recherche (nom/identifiant), filtre de statut et tri de colonne
/// sont désormais réellement appliqués sur <see cref="LignesAffichees"/>
/// (auparavant purement visuels) — même convention que les listes
/// précédentes (Matières, Examens…). "Exporter" (barre de sélection) est
/// désormais câblé, même patron CSV que MatieresListeViewModel.
///
/// Deuxième passe du même jour (audit dédié à cet écran) : le chip binaire
/// "Statut : Actif" devient un segmented control à 3 positions (même idiome
/// qu'EnseignantsListeViewModel.FiltreStatut), la recherche couvre aussi
/// Téléphone/Email, une vraie pagination 20/page apparaît (même convention
/// que Enseignants/Eleves), l'échec de chargement gagne un bouton
/// "Réessayer", et le menu de chaque ligne gagne "Réinitialiser le mot de
/// passe" et "Désactiver/Réactiver" — jusqu'ici construits (§62) mais
/// injoignables sans rouvrir la fiche de chaque utilisateur un par un.
/// Garde-fou anti-auto-verrouillage : <see cref="UtilisateurLigne.PeutDesactiver"/>/
/// <see cref="UtilisateurLigne.PeutReactiver"/> excluent déjà le compte
/// connecté ; <see cref="BasculerActifAsync"/> le revérifie ici par défense
/// en profondeur.
/// </summary>
public partial class UtilisateursListeViewModel : ViewModelBase, IDemandeNavigation
{
    // Actions affichées selon les droits (2026-10-30), mêmes droits que les services locaux.
    public bool PeutModifierCompte { get; } = GardeDroits.Autorise(CodesPermission.UtilisateurModifier);

    private readonly IUtilisateurRepository _serviceUtilisateurs;

    /// <summary>Taille de page de <see cref="LignesAffichees"/> : la liste
    /// complète est déjà chargée en mémoire (offline-first), paginer n'est
    /// qu'une découpe locale — même convention qu'EnseignantsListeViewModel.</summary>
    private const int TaillePage = 20;

    /// <summary>Tous les utilisateurs chargés — la sélection
    /// (<see cref="UtilisateurLigne.EstSelectionne"/>) porte sur ces
    /// instances, partagées avec <see cref="LignesAffichees"/>.</summary>
    public ObservableCollection<UtilisateurLigne> Lignes { get; } = [];

    /// <summary>Page courante, après filtre/recherche/tri, de
    /// <see cref="Lignes"/> — c'est cette collection que l'ItemsSource de la
    /// ListBox lie.</summary>
    public ObservableCollection<UtilisateurLigne> LignesAffichees { get; } = [];

    [ObservableProperty]
    public partial string TermeRecherche { get; set; } = string.Empty;

    partial void OnTermeRechercheChanged(string value)
    {
        PageActuelle = 1;
        AppliquerFiltreEtTri();
    }

    /// <summary>Position du segmented control de statut (remplace le chip
    /// binaire "Statut : Actif" — 2026-10-06, audit dédié à cet écran).
    /// Par défaut "Actifs" pour préserver le comportement déjà en place,
    /// désormais explorable vers Inactifs/Tous.</summary>
    [ObservableProperty]
    public partial FiltreStatutUtilisateur FiltreStatut { get; set; } = FiltreStatutUtilisateur.Actifs;

    partial void OnFiltreStatutChanged(FiltreStatutUtilisateur value)
    {
        PageActuelle = 1;
        AppliquerFiltreEtTri();
    }

    [ObservableProperty]
    public partial bool TriAscendant { get; set; } = true;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PagePrecedenteCommand))]
    [NotifyCanExecuteChangedFor(nameof(PageSuivanteCommand))]
    public partial int PageActuelle { get; set; } = 1;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PageSuivanteCommand))]
    public partial int NombreDePages { get; set; } = 1;

    [ObservableProperty]
    public partial string TexteAffichage { get; set; } = string.Empty;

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
    public partial string? MessageErreurExport { get; set; }
    partial void OnMessageErreurExportChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Echec(value); }

    [ObservableProperty]
    public partial string? MessageConfirmationExport { get; set; }
    partial void OnMessageConfirmationExportChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Succes(value); }

    /// <summary>Message distinct de l'export (2026-10-06, audit dédié) :
    /// chaque famille d'action a sa propre bannière, jamais un message
    /// générique partagé — succès de "Réinitialiser le mot de passe" ou de
    /// "Désactiver/Réactiver".</summary>
    [ObservableProperty]
    public partial string? MessageConfirmationAction { get; set; }
    partial void OnMessageConfirmationActionChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Succes(value); }

    [ObservableProperty]
    public partial string? MessageErreurAction { get; set; }
    partial void OnMessageErreurActionChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Echec(value); }

    /// <summary>Mot de passe temporaire révélé une seule fois après
    /// "Réinitialiser le mot de passe" depuis cette liste — même panneau et
    /// même garantie (jamais stocké en clair, jamais récupérable ensuite)
    /// que UtilisateursFicheViewModel/UtilisateursNouveauViewModel.</summary>
    [ObservableProperty]
    public partial string? MotDePasseGenere { get; set; }

    [ObservableProperty]
    public partial string? NomPourMotDePasseGenere { get; set; }

    [ObservableProperty]
    public partial bool MotDePasseCopie { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BarreSelectionVisible))]
    [NotifyPropertyChangedFor(nameof(TexteSelection))]
    public partial int NombreSelectionnes { get; set; }

    public bool BarreSelectionVisible => NombreSelectionnes > 0;

    public string TexteSelection => $"{NombreSelectionnes} utilisateur(s) sélectionné(s)";

    public bool ToutSelectionne
    {
        get => LignesAffichees.Count > 0 && LignesAffichees.All(l => l.EstSelectionne);
        set
        {
            foreach (var ligne in LignesAffichees) ligne.EstSelectionne = value;
        }
    }

    public UtilisateursListeViewModel() : this(ConteneurApplication.Fournisseur.GetRequiredService<IUtilisateurRepository>())
    {
    }

    public UtilisateursListeViewModel(IUtilisateurRepository serviceUtilisateurs)
    {
        _serviceUtilisateurs = serviceUtilisateurs;
        _ = ChargerUtilisateursAsync();
    }

    private async Task ChargerUtilisateursAsync()
    {
        EstChargement = true;
        ErreurChargement = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Vous devez être connecté pour consulter la liste des utilisateurs.";
            EstChargement = false;
            return;
        }

        if (!GardeDroits.AutoriseUnDe(CodesPermission.UtilisateurConsulter))
        {
            ErreurChargement = GardeDroits.MessageRefus("consulter cet écran");
            EstChargement = false;
            return;
        }

        try
        {
            var utilisateurs = await _serviceUtilisateurs.ObtenirUtilisateursAsync(CancellationToken.None);

            Lignes.Clear();
            foreach (var utilisateur in utilisateurs)
            {
                var ligne = new UtilisateurLigne(
                    utilisateur.Id, utilisateur.NomComplet, utilisateur.NomUtilisateur, utilisateur.Actif,
                    utilisateur.Telephone, utilisateur.Email, utilisateur.DerniereConnexion, utilisateur.TentativesEchec, utilisateur.VerrouilleJusquA,
                    utilisateur.RoleId, utilisateur.RoleNom, utilisateur.EstAdministrateurPrincipal);
                ligne.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(UtilisateurLigne.EstSelectionne)) RecalculerSelection();
                };
                Lignes.Add(ligne);
            }

            TexteEnTete = utilisateurs.Count switch
            {
                0 => "Aucun utilisateur",
                1 => "1 utilisateur",
                _ => $"{utilisateurs.Count} utilisateurs",
            };
            AppliquerFiltreEtTri();
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurChargement = ex.Message;
        }
        catch (DomainException ex)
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

    /// <summary>"Réessayer" (état d'échec de chargement, 2026-10-06, audit
    /// dédié) : jusqu'ici, un échec réseau au chargement initial n'avait
    /// aucun recours sans quitter l'écran et y revenir.</summary>
    [RelayCommand]
    private async Task Reessayer() => await ChargerUtilisateursAsync();

    private void AppliquerFiltreEtTri()
    {
        IEnumerable<UtilisateurLigne> filtrees = FiltreStatut switch
        {
            FiltreStatutUtilisateur.Actifs => Lignes.Where(l => l.Actif),
            FiltreStatutUtilisateur.Inactifs => Lignes.Where(l => !l.Actif),
            _ => Lignes.AsEnumerable(),
        };

        var terme = TermeRecherche.Trim();
        if (terme.Length > 0)
        {
            filtrees = filtrees.Where(l =>
                l.Nom.Contains(terme, StringComparison.OrdinalIgnoreCase) ||
                l.Identifiant.Contains(terme, StringComparison.OrdinalIgnoreCase) ||
                (l.Telephone is not null && l.Telephone.Contains(terme, StringComparison.OrdinalIgnoreCase)) ||
                (l.Email is not null && l.Email.Contains(terme, StringComparison.OrdinalIgnoreCase)));
        }

        filtrees = TriAscendant
            ? filtrees.OrderBy(l => l.Nom, StringComparer.OrdinalIgnoreCase)
            : filtrees.OrderByDescending(l => l.Nom, StringComparer.OrdinalIgnoreCase);

        var filtreesListe = filtrees.ToList();
        var total = filtreesListe.Count;
        NombreDePages = Math.Max(1, (int)Math.Ceiling(total / (double)TaillePage));
        if (PageActuelle > NombreDePages) PageActuelle = NombreDePages;
        if (PageActuelle < 1) PageActuelle = 1;

        LignesAffichees.Clear();
        foreach (var ligne in filtreesListe.Skip((PageActuelle - 1) * TaillePage).Take(TaillePage))
            LignesAffichees.Add(ligne);

        TexteToolbar = $"{total} sur {Lignes.Count}";
        TexteAffichage = total == 0
            ? "Aucun utilisateur ne correspond à ces critères"
            : $"Affichage de {(PageActuelle - 1) * TaillePage + 1} à {Math.Min(PageActuelle * TaillePage, total)} sur {total} utilisateur(s)";
        OnPropertyChanged(nameof(ToutSelectionne));
    }

    private void RecalculerSelection()
    {
        NombreSelectionnes = Lignes.Count(l => l.EstSelectionne);
        OnPropertyChanged(nameof(ToutSelectionne));
    }

    /// <summary>Tête de colonne "Utilisateur" : tri réellement câblé, même
    /// convention que MatieresListeViewModel.BasculerTri. "Statut" reste
    /// délibérément non triable (indicateur binaire déjà isolable par le
    /// segmented control, même raisonnement qu'EnseignantsListeViewModel).</summary>
    [RelayCommand]
    private void BasculerTri()
    {
        TriAscendant = !TriAscendant;
        PageActuelle = 1;
        AppliquerFiltreEtTri();
    }

    [RelayCommand(CanExecute = nameof(PeutPagePrecedente))]
    private void PagePrecedente()
    {
        PageActuelle--;
        AppliquerFiltreEtTri();
    }

    private bool PeutPagePrecedente() => PageActuelle > 1;

    [RelayCommand(CanExecute = nameof(PeutPageSuivante))]
    private void PageSuivante()
    {
        PageActuelle++;
        AppliquerFiltreEtTri();
    }

    private bool PeutPageSuivante() => PageActuelle < NombreDePages;

    [RelayCommand]
    private void AnnulerSelection()
    {
        foreach (var ligne in Lignes) ligne.EstSelectionne = false;
    }

    /// <summary>"Exporter" (barre de sélection) : même patron CSV que
    /// MatieresListeViewModel.ConstruireExportCsv — jusqu'ici inerte.</summary>
    public (string NomFichier, byte[] Contenu) ConstruireExportCsv()
    {
        var selection = Lignes.Where(l => l.EstSelectionne).ToList();
        var builder = new StringBuilder();
        builder.AppendLine("Nom complet;Identifiant;Statut;Téléphone;Email");
        foreach (var ligne in selection)
        {
            builder.AppendLine(string.Join(';',
                ChamperCsv(ligne.Nom),
                ChamperCsv(ligne.Identifiant),
                ChamperCsv(ligne.StatutLibelle),
                ChamperCsv(ligne.Telephone ?? string.Empty),
                ChamperCsv(ligne.Email ?? string.Empty)));
        }

        var nomFichier = $"utilisateurs-{DateTime.Today:yyyy-MM-dd}.csv";
        return (nomFichier, Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(builder.ToString())).ToArray());
    }

    private static string ChamperCsv(string valeur) => Utilitaires.ChampCsv.Ecrire(valeur);

    public void DemarrerExport()
    {
        MessageErreurExport = null;
        MessageConfirmationExport = null;
    }

    public void SignalerExportReussi(string nomFichier) => MessageConfirmationExport = $"Export enregistré : {nomFichier}.";

    public void SignalerExportEchoue(string raison) => MessageErreurExport = $"Impossible d'enregistrer le fichier : {raison}";

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    [RelayCommand]
    private void NaviguerVersNouvelUtilisateur() => NavigationDemandee?.Invoke(this, "utilisateurs-nouveau");

    /// <summary>"Voir la fiche" (menu "…" de chaque ligne) : navigation réelle
    /// vers la fiche complète de l'utilisateur — même patron que
    /// MatieresListeViewModel/EnseignantsListeViewModel.VoirFiche.</summary>
    [RelayCommand]
    private void VoirFiche(UtilisateurLigne ligne)
    {
        ContexteFicheUtilisateur.Prochain = ligne;
        NavigationDemandee?.Invoke(this, "utilisateurs-fiche");
    }

    /// <summary>"Désactiver"/"Réactiver" (menu "…" de chaque ligne, 2026-10-06,
    /// audit dédié) : jusqu'ici construit (§62) mais injoignable sans rouvrir
    /// la fiche. Même modale de confirmation générique qu'EnseignantsListeViewModel.
    /// Garde-fou anti-auto-verrouillage revérifié ici par défense en
    /// profondeur, même si le bouton correspondant est déjà masqué
    /// (UtilisateurLigne.PeutDesactiver/PeutReactiver).</summary>
    [RelayCommand]
    private async Task BasculerActifAsync(UtilisateurLigne ligne)
    {
        if (ligne.EstCompteConnecte)
        {
            MessageErreurAction = "Vous ne pouvez pas désactiver votre propre compte.";
            return;
        }
        if (ligne.EstAdministrateurPrincipal)
        {
            MessageErreurAction = "L'administrateur principal ne peut pas être désactivé.";
            return;
        }

        var nouvelActif = !ligne.Actif;
        var titre = nouvelActif ? "Réactiver ce compte ?" : "Désactiver ce compte ?";
        var message = nouvelActif
            ? $"{ligne.Nom} redeviendra actif et pourra de nouveau se connecter."
            : $"{ligne.Nom} sera marqué comme inactif et ne pourra plus se connecter. Le compte restera consultable et pourra être réactivé plus tard.";

        MessageConfirmationAction = null;
        MessageErreurAction = null;

        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            titre, message,
            ct => _serviceUtilisateurs.ChangerStatutActifAsync(ligne.Id, nouvelActif, ct),
            texteConfirmer: nouvelActif ? "Réactiver" : "Désactiver",
            destructif: !nouvelActif);

        if (confirme)
        {
            await ChargerUtilisateursAsync();
            MessageConfirmationAction = nouvelActif
                ? $"{ligne.Nom} a été réactivé."
                : $"{ligne.Nom} a été désactivé.";
        }
    }

    /// <summary>"Réinitialiser le mot de passe" (menu "…" de chaque ligne,
    /// 2026-10-06, audit dédié) : même patron que
    /// UtilisateursFicheViewModel.ReinitialiserMotDePasseAsync — la modale
    /// ReinitialiserMotDePasseViewModel rend le mot de passe temporaire
    /// généré par le serveur, révélé une seule fois.</summary>
    [RelayCommand]
    private async Task ReinitialiserMotDePasseAsync(UtilisateurLigne ligne)
    {
        MessageConfirmationAction = null;
        MessageErreurAction = null;

        // L'administrateur confirme avec son propre mot de passe (revérifié par le serveur) ; la modale rend le mot de passe temporaire.
        var motDePasse = await ServiceModal.Instance.OuvrirAsync(new ReinitialiserMotDePasseViewModel(ligne.Id, ligne.Nom, _serviceUtilisateurs));
        if (motDePasse is not null)
        {
            MotDePasseGenere = motDePasse;
            NomPourMotDePasseGenere = ligne.Nom;
            MotDePasseCopie = false;
        }
    }

    /// <summary>Appelée par le code-behind après une écriture réussie dans le
    /// presse-papiers (dépendance de plateforme — même séparation que
    /// UtilisateursFicheViewModel/UtilisateursNouveauViewModel).</summary>
    public void SignalerMotDePasseCopie() => MotDePasseCopie = true;

    [RelayCommand]
    private void FermerPanneauMotDePasse()
    {
        MotDePasseGenere = null;
        NomPourMotDePasseGenere = null;
        MotDePasseCopie = false;
    }
}
