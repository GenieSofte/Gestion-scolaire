using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Utilisateurs;

/// <summary>
/// Alimente UtilisateursFicheView : la fiche détail d'un utilisateur.
///
/// Réécriture du 2026-10-06 (audit équipe pluridisciplinaire, RAPPORT.md
/// §62) : Téléphone/Email/Dernière connexion/Tentatives d'échec/Verrouillé
/// jusqu'à sont désormais liés dynamiquement (ces données existent
/// réellement dans l'entité Domain et sont exposées par
/// <see cref="UtilisateurApiDto"/> depuis ce même chantier — elles étaient
/// auparavant du texte XAML codé en dur). "Modifier les rôles" a disparu
/// (aucune fonctionnalité réelle derrière, même raison que le retrait de la
/// carte "Rôles et accès" sur l'écran de création). "Désactiver ce compte" /
/// "Réactiver" et "Réinitialiser le mot de passe" sont désormais câblés —
/// la première via la modale de confirmation générique déjà établie
/// (ServiceModal.ConfirmerAsync, même patron qu'EnseignantsFicheViewModel),
/// la seconde affichant le mot de passe temporaire généré une seule fois,
/// même panneau que UtilisateursNouveauViewModel.
/// </summary>
public sealed partial class UtilisateursFicheViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IUtilisateurRepository _serviceUtilisateurs;
    private readonly IRoleRepository _serviceRoles;
    private readonly Guid _utilisateurId;
    private string? _motDePasseReinitialiseTemp;

    /// <summary>Non nul si la session connectée n'a pas la permission de consulter cet écran — la
    /// vue affiche alors ce message à la place de la fiche (2026-10-17, sous-projet 1 du masquage
    /// d'écrans sensibles).</summary>
    public string? AccesRefuseMessage { get; }

    public string NomAffiche { get; }
    public string InitialesAffichees { get; }
    public string IdentifiantAffiche { get; }
    public string TelephoneAffiche { get; }
    public string EmailAffiche { get; }
    public string DerniereConnexionAffichee { get; }
    public string TentativesEchecAffichees { get; }
    public string VerrouilleJusquAAffiche { get; }

    [ObservableProperty]
    public partial string RoleAffiche { get; set; }

    [ObservableProperty]
    public partial Guid? RoleIdAffiche { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatutAffiche))]
    [NotifyPropertyChangedFor(nameof(TexteBasculerActif))]
    public partial bool ActifAffiche { get; set; }

    public string StatutAffiche => ActifAffiche ? "Actif" : "Inactif";
    public string TexteBasculerActif => ActifAffiche ? "Désactiver ce compte" : "Réactiver ce compte";

    /// <summary>Non nul uniquement entre une réinitialisation réussie et la
    /// fermeture explicite du panneau — jamais stocké en clair ni
    /// récupérable ensuite (même garantie que UtilisateursNouveauViewModel).</summary>
    [ObservableProperty]
    public partial string? MotDePasseGenere { get; set; }

    [ObservableProperty]
    public partial bool MotDePasseCopie { get; set; }

    /// <summary>Fil d'Ariane (utilisateurs-fiche.html:78-82).</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; }

    public UtilisateursFicheViewModel()
        : this(
            ConteneurApplication.Fournisseur.GetRequiredService<IUtilisateurRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IRoleRepository>())
    {
    }

    public UtilisateursFicheViewModel(IUtilisateurRepository serviceUtilisateurs, IRoleRepository serviceRoles)
    {
        _serviceUtilisateurs = serviceUtilisateurs;
        _serviceRoles = serviceRoles;

        AccesRefuseMessage = GardeDroits.AutoriseUnDe(CodesPermission.UtilisateurConsulter)
            ? null
            : GardeDroits.MessageRefus("consulter cet écran");

        var utilisateur = AccesRefuseMessage is null ? ContexteFicheUtilisateur.Prochain : null;
        ContexteFicheUtilisateur.Prochain = null;

        _utilisateurId = utilisateur?.Id ?? Guid.Empty;
        NomAffiche = utilisateur?.Nom ?? "Amadou Souley";
        InitialesAffichees = utilisateur?.Initiales ?? "AS";
        IdentifiantAffiche = utilisateur?.Identifiant ?? "amadou.souley";
        ActifAffiche = utilisateur?.Actif ?? true;
        TelephoneAffiche = utilisateur?.Telephone ?? "Non renseigné";
        EmailAffiche = utilisateur?.Email ?? "Non renseigné";
        DerniereConnexionAffichee = utilisateur?.DerniereConnexion is { } derniere
            ? derniere.ToLocalTime().ToString("dd/MM/yyyy HH:mm")
            : "Jamais connecté";
        TentativesEchecAffichees = (utilisateur?.TentativesEchec ?? 0).ToString();
        VerrouilleJusquAAffiche = utilisateur?.VerrouilleJusquA is { } verrou
            ? verrou.ToLocalTime().ToString("dd/MM/yyyy HH:mm")
            : "—";
        RoleAffiche = utilisateur?.RoleAffiche ?? "Aucun rôle";
        RoleIdAffiche = utilisateur?.RoleId;

        FilAriane =
        [
            new("Utilisateurs", false),
            new(NomAffiche, true),
        ];
    }

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    /// <summary>Bouton retour (utilisateurs-fiche.html:85) : cible réellement
    /// la liste des utilisateurs — même patron que les fiches précédentes.</summary>
    [RelayCommand]
    private void Retour() => NavigationDemandee?.Invoke(this, "utilisateurs");

    /// <summary>Vrai si cette fiche est celle du compte actuellement connecté
    /// — garde-fou anti-auto-verrouillage (2026-10-06, audit équipe
    /// pluridisciplinaire) : jusqu'ici absent, un administrateur pouvait se
    /// désactiver lui-même depuis sa propre fiche sans aucun avertissement.</summary>
    public bool EstCompteConnecte => _utilisateurId != Guid.Empty && _utilisateurId == SessionUtilisateur.UtilisateurId;

    /// <summary>Couvre "Réinitialiser le mot de passe" : réinitialiser son
    /// propre mot de passe n'a rien de dangereux (aucun risque de
    /// verrouillage), reste donc permis même sur son propre compte.</summary>
    private bool PeutAgirSurLeCompte => _utilisateurId != Guid.Empty;

    /// <summary>Couvre "Désactiver ce compte"/"Réactiver" uniquement — exclut
    /// le compte connecté, contrairement à <see cref="PeutAgirSurLeCompte"/>.</summary>
    private bool PeutBasculerActif => _utilisateurId != Guid.Empty && !EstCompteConnecte;

    /// <summary>"Désactiver ce compte" / "Réactiver" (menu "…") : même modale
    /// de confirmation générique qu'EnseignantsFicheViewModel.BasculerActifAsync
    /// — gère déjà chargement et erreur réseau sans fermeture prématurée.</summary>
    [RelayCommand(CanExecute = nameof(PeutBasculerActif))]
    private async Task BasculerActifAsync()
    {
        var nouvelActif = !ActifAffiche;
        var titre = nouvelActif ? "Réactiver ce compte ?" : "Désactiver ce compte ?";
        var message = nouvelActif
            ? $"{NomAffiche} redeviendra actif et pourra de nouveau se connecter."
            : $"{NomAffiche} sera marqué comme inactif et ne pourra plus se connecter. Le compte restera consultable et pourra être réactivé plus tard.";

        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            titre, message,
            ct => _serviceUtilisateurs.ChangerStatutActifAsync(_utilisateurId, nouvelActif, ct),
            texteConfirmer: nouvelActif ? "Réactiver" : "Désactiver",
            destructif: !nouvelActif);

        if (confirme) ActifAffiche = nouvelActif;
    }

    /// <summary>"Réinitialiser le mot de passe" : le mot de passe temporaire
    /// généré par le serveur est capturé dans la fermeture passée à la
    /// modale de confirmation, puis affiché une seule fois dans le même
    /// panneau que UtilisateursNouveauViewModel.</summary>
    [RelayCommand(CanExecute = nameof(PeutAgirSurLeCompte))]
    private async Task ReinitialiserMotDePasseAsync()
    {
        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            "Réinitialiser le mot de passe ?",
            $"{NomAffiche} devra se connecter avec un nouveau mot de passe temporaire, puis en définir un personnel. L'ancien mot de passe ne fonctionnera plus immédiatement après.",
            async ct => _motDePasseReinitialiseTemp = await _serviceUtilisateurs.ReinitialiserMotDePasseAsync(_utilisateurId, ct),
            texteConfirmer: "Réinitialiser");

        if (confirme && _motDePasseReinitialiseTemp is { } motDePasse)
        {
            MotDePasseGenere = motDePasse;
            MotDePasseCopie = false;
            _motDePasseReinitialiseTemp = null;
        }
    }

    /// <summary>"Changer de rôle" (menu "…", audit RBAC 2026-10-07) : ouvre la modale dédiée
    /// (ComboBox, pas la carte à 10 cases retirée le 2026-10-06) — remplace immédiatement le rôle
    /// actuel, voir AssignerRoleUtilisateurHandler.</summary>
    [RelayCommand(CanExecute = nameof(PeutAgirSurLeCompte))]
    private async Task ChangerRoleAsync()
    {
        var vm = new ChangerRoleViewModel(_utilisateurId, NomAffiche, RoleIdAffiche, _serviceUtilisateurs, _serviceRoles);
        var confirme = await ServiceModal.Instance.OuvrirAsync(vm);
        if (confirme == true && vm.RoleSelectionne is { } role)
        {
            RoleAffiche = role.Nom;
            RoleIdAffiche = role.Id;
        }
    }

    /// <summary>Appelée par le code-behind après une écriture réussie dans le
    /// presse-papiers (dépendance de plateforme — même séparation que
    /// UtilisateursNouveauViewModel).</summary>
    public void SignalerMotDePasseCopie() => MotDePasseCopie = true;

    [RelayCommand]
    private void FermerPanneauMotDePasse()
    {
        MotDePasseGenere = null;
        MotDePasseCopie = false;
    }
}
