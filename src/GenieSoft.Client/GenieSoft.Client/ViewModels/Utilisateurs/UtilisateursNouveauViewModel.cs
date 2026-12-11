using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Utilisateurs;

/// <summary>
/// Alimente UtilisateursNouveauView, appelant réellement POST /api/utilisateurs.
///
/// Réécriture du 2026-10-06 (audit équipe pluridisciplinaire, RAPPORT.md §62) :
/// le champ "Mot de passe" a disparu — un administrateur qui invente un mot
/// de passe pour un tiers produit systématiquement des mots de passe faibles
/// ou réutilisés (NIST 800-63B). Le serveur génère désormais un mot de passe
/// temporaire à forte entropie, rendu une seule fois à la création
/// (<see cref="MotDePasseGenere"/>) ; <c>DoitChangerMotDePasse</c> est posé à
/// vrai côté serveur, donc l'écran "première connexion" déjà existant du
/// client (PremiereConnexionViewModel) force son remplacement avant tout
/// accès au reste de l'application — aucun nouveau flux à construire.
///
/// Le groupe "Rôles et accès" (10 cases + rôle principal) a été retiré le
/// 2026-10-06 : il était interactif et validé, mais ne correspondait à aucune
/// fonctionnalité réelle (aucune Api n'exposait encore Role/UtilisateurRole).
/// Téléphone/Email restent et sont désormais réellement transmis à l'Api
/// (l'entité Domain les supporte depuis ce même chantier).
///
/// Audit RBAC du 2026-10-07 (RAPPORT.md) : une simple ComboBox "Rôle" (choix
/// unique parmi les rôles système réels — Administrateur/Enseignant/
/// Secrétariat/Comptable/Vie scolaire) remplace l'ancienne carte à 10 cases,
/// cette fois réellement persistée (POST /api/utilisateurs crée désormais la
/// UtilisateurRole dans la même transaction). Obligatoire : un utilisateur
/// créé sans rôle n'a aucune permission, un compte fonctionnel en apparence
/// mais inutilisable.
/// </summary>
public partial class UtilisateursNouveauViewModel : ViewModelBase, IDemandeNavigation
{
    /// <summary>utilisateurs-nouveau.html: même format d'email simple que les
    /// formulaires précédents (ElevesNouveauViewModel.FormatEmailSimple,
    /// etc.) : pas de validation RFC complète.</summary>
    private static readonly Regex FormatEmailSimple = new(@"^\S+@\S+\.\S+$", RegexOptions.Compiled);

    /// <summary>utilisateurs-nouveau.html:268 : après normalisation/minuscule,
    /// tout caractère qui n'est ni une lettre a-z ni un espace est retiré.</summary>
    private static readonly Regex CaractereNonRetenu = new(@"[^a-z\s]", RegexOptions.Compiled);

    private readonly IUtilisateurRepository _serviceUtilisateurs;
    private readonly IRoleRepository _serviceRoles;

    /// <summary>Drapeau <c>identifiantTouched</c> du JS source (:262) : passe
    /// à vrai dès la première frappe RÉELLE de l'utilisateur dans le champ
    /// Nom d'utilisateur, et reste vrai pour le reste de la session du
    /// formulaire — plus aucune génération automatique ensuite.</summary>
    private bool _identifiantModifieManuel;

    /// <summary>Distingue une écriture programmatique de <see cref="Identifiant"/>
    /// (faite par <see cref="GenererIdentifiantSuggere"/> elle-même) d'une
    /// vraie frappe utilisateur : sans ce drapeau, OnIdentifiantChanged
    /// positionnerait <see cref="_identifiantModifieManuel"/> à vrai dès le
    /// premier calcul automatique lui-même, désactivant la génération après
    /// une seule lettre du nom complet.</summary>
    private bool _enTrainDeGenererIdentifiant;

    /// <summary>Fil d'Ariane (utilisateurs-nouveau.html:79-83).</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } =
    [
        new("Utilisateurs", false),
        new("Nouvel utilisateur", true),
    ];

    // ---------- Identité (utilisateurs-nouveau.html:94-117) ----------

    [ObservableProperty]
    public partial string NomComplet { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NomCompletErreur { get; set; }

    [ObservableProperty]
    public partial string Identifiant { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? IdentifiantErreur { get; set; }

    [ObservableProperty]
    public partial string Telephone { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Email { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? EmailErreur { get; set; }

    // ---------- Rôle (audit RBAC, 2026-10-07) ----------

    /// <summary>Non nul si la session connectée n'a pas la permission de consulter cet écran — la
    /// vue affiche alors ce message à la place du formulaire (2026-10-17, sous-projet 1 du
    /// masquage d'écrans sensibles).</summary>
    public string? AccesRefuseMessage { get; }

    public ObservableCollection<RoleApiDto> RolesDisponibles { get; } = [];

    [ObservableProperty]
    public partial RoleApiDto? RoleSelectionne { get; set; }

    [ObservableProperty]
    public partial string? RoleErreur { get; set; }

    // ---------- Compte Enseignant lié à sa fiche (RAPPORT.md §143) ----------

    /// <summary>Enseignants actifs qui n'ont pas encore d'accès : un compte Enseignant est toujours lié à l'un d'eux.</summary>
    public ObservableCollection<EnseignantApiDto> EnseignantsSansCompte { get; } = [];

    [ObservableProperty]
    public partial EnseignantApiDto? EnseignantSelectionne { get; set; }

    [ObservableProperty]
    public partial string? EnseignantErreur { get; set; }

    public bool EstRoleEnseignant => RoleSelectionne?.Code == GenieSoft.Domain.Regles.PerimetreEnseignant.CodeRole;

    partial void OnRoleSelectionneChanged(RoleApiDto? value)
    {
        OnPropertyChanged(nameof(EstRoleEnseignant));
        if (!EstRoleEnseignant)
        {
            EnseignantSelectionne = null;
            EnseignantErreur = null;
        }
    }

    partial void OnEnseignantSelectionneChanged(EnseignantApiDto? value)
    {
        EnseignantErreur = null;
        // Le nom complet reprend celui de la fiche, s'il n'a pas déjà été saisi.
        if (value is not null && string.IsNullOrWhiteSpace(NomComplet)) NomComplet = $"{value.Prenom} {value.Nom}";
    }

    /// <summary>Fiche choisie avant d'ouvrir l'écran (« Créer son accès » depuis la fiche d'un enseignant).</summary>
    public static Guid? EnseignantPreselectionne { get; set; }

    // ---------- Barre d'action ----------

    [ObservableProperty]
    public partial bool EstEnvoiEnCours { get; set; }

    [ObservableProperty]
    public partial string StatutFormulaire { get; set; } = "Aucune modification enregistrée";

    // ---------- Panneau "mot de passe temporaire" (2026-10-06, §62) ----------

    /// <summary>Non nul uniquement entre la création réussie et la fermeture
    /// explicite du panneau (<see cref="FermerPanneauMotDePasse"/>) — ce mot
    /// de passe n'est jamais stocké en clair ni récupérable ensuite, donc ce
    /// panneau est la seule occasion de le voir.</summary>
    [ObservableProperty]
    public partial string? MotDePasseGenere { get; set; }

    /// <summary>Nom complet du compte créé — renommé le 2026-10-19 (Point 3.1 de l'audit) : son
    /// ancien nom <c>NomUtilisateurCree</c> laissait croire qu'il portait l'identifiant de connexion,
    /// alors qu'il a toujours contenu le nom complet (<see cref="NomComplet"/>). C'est <see
    /// cref="IdentifiantCree"/> ci-dessous qui porte le vrai identifiant à communiquer.</summary>
    [ObservableProperty]
    public partial string? NomCompletCree { get; set; }

    /// <summary>Identifiant de connexion réel du compte créé (Point 3.1 de l'audit, RECOMMANDATIONS.md) :
    /// jusqu'ici absent du panneau de succès, qui n'affichait que le nom complet — un administrateur
    /// tendait alors à transmettre le nom complet comme identifiant de connexion, provoquant
    /// "identifiants incorrects" à la première connexion.</summary>
    [ObservableProperty]
    public partial string? IdentifiantCree { get; set; }

    /// <summary>Bascule "Copier" -&gt; "Copié" après un clic réussi — posée par
    /// le code-behind (le presse-papiers est une dépendance de plateforme,
    /// même séparation que StorageProvider pour Statistiques/Matières), pas
    /// de retour automatique (aucun timer d'auto-dismiss ailleurs dans ce
    /// client).</summary>
    [ObservableProperty]
    public partial bool MotDePasseCopie { get; set; }

    /// <summary>Même bascule que <see cref="MotDePasseCopie"/>, pour le bouton "Copier" de
    /// l'identifiant.</summary>
    [ObservableProperty]
    public partial bool IdentifiantCopie { get; set; }

    public UtilisateursNouveauViewModel()
        : this(
            ConteneurApplication.Fournisseur.GetRequiredService<IUtilisateurRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IRoleRepository>(),
            ConteneurApplication.Fournisseur.GetService<IEnseignantRepository>())
    {
    }

    private readonly IEnseignantRepository? _serviceEnseignants;
    private readonly Guid? _preselection;

    public UtilisateursNouveauViewModel(IUtilisateurRepository serviceUtilisateurs, IRoleRepository serviceRoles,
        IEnseignantRepository? serviceEnseignants = null)
    {
        _serviceEnseignants = serviceEnseignants;
        _preselection = EnseignantPreselectionne;
        EnseignantPreselectionne = null;
        _serviceUtilisateurs = serviceUtilisateurs;
        _serviceRoles = serviceRoles;

        AccesRefuseMessage = GardeDroits.AutoriseUnDe(CodesPermission.UtilisateurConsulter)
            ? null
            : GardeDroits.MessageRefus("consulter cet écran");

        if (AccesRefuseMessage is null)
        {
            _ = ChargerRolesAsync();
        }
    }

    private async Task ChargerRolesAsync()
    {
        try
        {
            var roles = await _serviceRoles.ObtenirRolesAsync(CancellationToken.None);
            RolesDisponibles.Clear();
            foreach (var role in roles.OrderBy(r => r.Nom)) RolesDisponibles.Add(role);

            if (_serviceEnseignants is not null)
            {
                var enseignants = await _serviceEnseignants.ObtenirEnseignantsAsync(CancellationToken.None);
                EnseignantsSansCompte.Clear();
                foreach (var e in enseignants.Where(e => e.Actif && e.UtilisateurId is null).OrderBy(e => e.Nom).ThenBy(e => e.Prenom))
                    EnseignantsSansCompte.Add(e);

                if (_preselection is { } id && EnseignantsSansCompte.FirstOrDefault(e => e.Id == id) is { } choisi)
                {
                    RoleSelectionne = RolesDisponibles.FirstOrDefault(r => r.Code == GenieSoft.Domain.Regles.PerimetreEnseignant.CodeRole);
                    EnseignantSelectionne = choisi;
                }
            }
        }
        catch (AppelApiEchoueException)
        {
            // Purement décoratif si la liste échoue à charger : le ComboBox reste vide, RoleErreur
            // ("Le rôle est obligatoire.") empêchera simplement la soumission tant que l'administrateur
            // ne réessaie pas (même esprit que le badge Finances de AppShell, jamais bloquant).
        }
    }

    // ---------- markDirty (utilisateurs-nouveau.html:248-250) ----------

    partial void OnTelephoneChanged(string value) => MarquerModifie();
    partial void OnEmailChanged(string value) => MarquerModifie();

    private void MarquerModifie() => StatutFormulaire = "Modifications non enregistrées";

    /// <summary>
    /// Nom complet (utilisateurs-nouveau.html:264-270) : tant que l'utilisateur
    /// n'a pas lui-même modifié le champ Identifiant, chaque frappe ici
    /// recalcule et réécrit Identifiant en entier (pas un simple préfixe :
    /// le JS régénère tout le slug à chaque frappe, y compris si l'utilisateur
    /// avait laissé "Rabi" et tape maintenant "Rabi Idrissa").
    /// </summary>
    partial void OnNomCompletChanged(string value)
    {
        MarquerModifie();

        if (_identifiantModifieManuel) return;

        var suggestion = GenererIdentifiantSuggere(value);
        _enTrainDeGenererIdentifiant = true;
        Identifiant = suggestion;
        _enTrainDeGenererIdentifiant = false;
    }

    /// <summary>
    /// Identifiant (:263, identifiantTouched = true). Ne positionne le
    /// drapeau "modifié manuellement" QUE si ce changement ne vient pas de
    /// <see cref="OnNomCompletChanged"/> lui-même (voir le commentaire de
    /// <see cref="_enTrainDeGenererIdentifiant"/>).
    /// </summary>
    partial void OnIdentifiantChanged(string value)
    {
        MarquerModifie();
        if (!_enTrainDeGenererIdentifiant) _identifiantModifieManuel = true;
    }

    /// <summary>
    /// Règle de conversion nom complet -> identifiant (utilisateurs-nouveau.html:
    /// 266-268) : normalize('NFD') puis retrait des diacritiques (catégorie
    /// Unicode NonSpacingMark, l'équivalent .NET de la classe de caractères
    /// combinants retirée par le JS), minuscules, retrait de tout caractère
    /// qui n'est pas une lettre a-z ou un espace, découpage sur les espaces,
    /// jointure par points. Exemple : "Rabi Idrissa" -&gt; "rabi.idrissa".
    /// </summary>
    private static string GenererIdentifiantSuggere(string nomComplet)
    {
        var decompose = nomComplet.Normalize(NormalizationForm.FormD);
        var sansDiacritiques = new StringBuilder(decompose.Length);
        foreach (var caractere in decompose)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caractere) != UnicodeCategory.NonSpacingMark)
            {
                sansDiacritiques.Append(caractere);
            }
        }

        var minuscule = sansDiacritiques.ToString().ToLowerInvariant();
        var filtre = CaractereNonRetenu.Replace(minuscule, string.Empty).Trim();
        var segments = filtre.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return string.Join(".", segments);
    }

    /// <summary>
    /// utilisateurs-nouveau.html:312-329 (submit du formulaire), adapté au
    /// 2026-10-06 : plus de validation de mot de passe ni de rôles (retirés),
    /// Téléphone/Email réellement transmis. En cas de succès, le formulaire
    /// N'EST PAS encore réinitialisé — le panneau "mot de passe temporaire"
    /// doit d'abord être fermé explicitement (<see cref="FermerPanneauMotDePasse"/>),
    /// pour qu'un administrateur ne puisse pas perdre ce mot de passe par un
    /// clic accidentel ailleurs.
    /// </summary>
    [RelayCommand]
    private async Task Creer()
    {
        NomCompletErreur = string.IsNullOrWhiteSpace(NomComplet) ? "Le nom complet est obligatoire." : null;
        IdentifiantErreur = string.IsNullOrWhiteSpace(Identifiant) ? "Le nom d'utilisateur est obligatoire." : null;
        RoleErreur = RoleSelectionne is null ? "Le rôle est obligatoire." : null;
        EnseignantErreur = EstRoleEnseignant && EnseignantSelectionne is null
            ? (EnseignantsSansCompte.Count == 0
                ? "Aucun enseignant n'attend d'accès : créez d'abord sa fiche dans Enseignants."
                : "Choisissez l'enseignant à qui appartient ce compte.")
            : null;

        var email = Email.Trim();
        EmailErreur = email.Length > 0 && !FormatEmailSimple.IsMatch(email) ? "Cette adresse email n'est pas valide." : null;

        if (NomCompletErreur is not null || IdentifiantErreur is not null || RoleErreur is not null || EmailErreur is not null
            || EnseignantErreur is not null)
        {
            // utilisateurs-nouveau.html:328 : apostrophe typographique '’', pas '.
            StatutFormulaire = "Corrigez les champs en rouge avant d’enregistrer";
            return;
        }

        EstEnvoiEnCours = true;
        StatutFormulaire = "Enregistrement…";
        try
        {
            var telephone = Telephone.Trim();
            var requete = new CreerUtilisateurApiRequest(
                Identifiant, NomComplet, RoleSelectionne!.Id, telephone.Length > 0 ? telephone : null, email.Length > 0 ? email : null,
                EstRoleEnseignant ? EnseignantSelectionne?.Id : null);
            var resultat = await _serviceUtilisateurs.CreerUtilisateurAsync(requete, CancellationToken.None);

            NomCompletCree = NomComplet;
            IdentifiantCree = Identifiant;
            MotDePasseGenere = resultat.MotDePasseTemporaire;
            MotDePasseCopie = false;
            IdentifiantCopie = false;
            StatutFormulaire = EstRoleEnseignant && EnseignantSelectionne is { } lie
                ? $"Accès créé pour {lie.Prenom} {lie.Nom} : il verra uniquement ses classes et ses matières."
                : "Utilisateur créé avec succès."; ServiceNotifications.Instance.Succes(StatutFormulaire);
            if (EstRoleEnseignant && EnseignantSelectionne is { } retire) EnseignantsSansCompte.Remove(retire);
        }
        catch (AppelApiEchoueException ex)
        {
            StatutFormulaire = $"Impossible de créer l'utilisateur : {ex.Message}"; ServiceNotifications.Instance.Echec(StatutFormulaire);
        }
        catch (DomainException ex)
        {
            StatutFormulaire = $"Impossible de créer l'utilisateur : {ex.Message}"; ServiceNotifications.Instance.Echec(StatutFormulaire);
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            StatutFormulaire = $"Impossible de créer l'utilisateur : {TraducteurErreurs.VersMessageHumain(ex)}";
            ServiceNotifications.Instance.Echec(StatutFormulaire, () => CreerCommand.ExecuteAsync(null)); // nom unique côté serveur : pas de doublon
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException)
        {
            StatutFormulaire = "Impossible de créer l'utilisateur : ce nom d'utilisateur est déjà utilisé."; ServiceNotifications.Instance.Echec(StatutFormulaire);
        }
        finally
        {
            EstEnvoiEnCours = false;
        }
    }

    /// <summary>Appelée par le code-behind après une écriture réussie dans le
    /// presse-papiers (TopLevel.Clipboard, dépendance de plateforme — voir le
    /// commentaire de <see cref="MotDePasseCopie"/>).</summary>
    public void SignalerMotDePasseCopie() => MotDePasseCopie = true;

    /// <summary>Appelée par le code-behind après une écriture réussie de l'identifiant
    /// dans le presse-papiers (même mécanisme que <see cref="SignalerMotDePasseCopie"/>).</summary>
    public void SignalerIdentifiantCopie() => IdentifiantCopie = true;

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    /// <summary>"Annuler" : navigation réelle vers la liste, même correctif
    /// que ClassesNouveauViewModel/ElevesNouveauViewModel/MatieresNouveauViewModel
    /// (RAPPORT.md §44/§55) — jusqu'ici inerte sur cet écran.</summary>
    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnvoiEnCours) NavigationDemandee?.Invoke(this, "utilisateurs");
    }

    /// <summary>Appelé par le code-behind de la vue sur Breadcrumb.MaillonClique
    /// (le maillon "Utilisateurs", jamais le maillon courant "Nouvel utilisateur").</summary>
    public void RetournerVersListe()
    {
        if (!EstEnvoiEnCours) NavigationDemandee?.Invoke(this, "utilisateurs");
    }

    /// <summary>Fermeture explicite du panneau "mot de passe temporaire" —
    /// l'administrateur confirme qu'il l'a transmis, et seulement alors le
    /// formulaire se réinitialise pour une prochaine création.</summary>
    [RelayCommand]
    private void FermerPanneauMotDePasse()
    {
        MotDePasseGenere = null;
        NomCompletCree = null;
        IdentifiantCree = null;
        MotDePasseCopie = false;
        IdentifiantCopie = false;

        NomComplet = string.Empty;
        Identifiant = string.Empty;
        Telephone = string.Empty;
        Email = string.Empty;
        RoleSelectionne = null;
        RoleErreur = null;
        EnseignantSelectionne = null;
        EnseignantErreur = null;
        _identifiantModifieManuel = false;
        StatutFormulaire = "Aucune modification enregistrée";
    }
}
