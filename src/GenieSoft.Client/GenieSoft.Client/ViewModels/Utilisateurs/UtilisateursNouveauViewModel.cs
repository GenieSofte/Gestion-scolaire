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
/// Alimente UtilisateursNouveauView, appelant réellement POST /api/utilisateurs
/// — fusion du câblage Api de l'ami avec la fidélité de transcription
/// d'origine (utilisateurs-nouveau.html, 360 lignes).
///
/// Ce que l'Api ajoute de réel par rapport à la maquette d'origine : Mot de
/// passe (12 caractères minimum, CreerUtilisateurValidator), EXIGÉ par l'Api
/// mais absent de la maquette (qui générait un mot de passe temporaire côté
/// serveur et l'affichait dans une vue de succès hors périmètre) — AJOUTÉ
/// ici, avec sa propre validation.
///
/// Ce qui a été RESTAURÉ après le premier câblage de l'ami (qui les avait
/// retirés) : Téléphone/Email — aucun des deux ne dépend d'un endpoint
/// manquant, rien ne justifiait de les retirer en même temps que les champs
/// non envoyés. Le groupe "Rôles et accès" ENTIER (10 cases + rôle
/// principal, RoleOption/RolesDisponibles/RolePrincipalSelectionne/
/// SynchroniserRolePrincipal) EST bien lié à une fonctionnalité qui n'existe
/// pas encore côté Api (le Domain a les entités Role/UtilisateurRole, mais
/// aucune Api ne les expose encore aujourd'hui, ni en lecture ni en
/// écriture) : conservé VISIBLE, INTERACTIF et VALIDÉ comme avant (la
/// synchronisation du rôle principal reste un comportement purement local,
/// aucun appel réseau), mais explicitement non envoyé au submit — voir la
/// note sur la carte "Rôles et accès" plus bas et dans la vue, même patron
/// que la carte "Tuteur principal" du commit de référence 6a78c5f.
/// </summary>
public partial class UtilisateursNouveauViewModel : ViewModelBase
{
    /// <summary>utilisateurs-nouveau.html: même format d'email simple que les
    /// formulaires précédents (ElevesNouveauViewModel.FormatEmailSimple,
    /// etc.) : pas de validation RFC complète.</summary>
    private static readonly Regex FormatEmailSimple = new(@"^\S+@\S+\.\S+$", RegexOptions.Compiled);

    /// <summary>utilisateurs-nouveau.html:268 : après normalisation/minuscule,
    /// tout caractère qui n'est ni une lettre a-z ni un espace est retiré.</summary>
    private static readonly Regex CaractereNonRetenu = new(@"[^a-z\s]", RegexOptions.Compiled);

    /// <summary>Option "Cochez au moins un rôle" (utilisateurs-nouveau.html:
    /// 145, l'unique &lt;option&gt; du ComboBox désactivé quand aucun rôle
    /// n'est coché).</summary>
    private const string PlaceholderAucunRole = "Cochez au moins un rôle";

    /// <summary>Option placeholder "Sélectionner…" (:289) — TOUJOURS en tête
    /// de la liste dès qu'au moins un rôle est coché, y compris quand la
    /// sélection retombe dessus après un recalcul (brief D4, cas 3).</summary>
    private const string PlaceholderSelection = "Sélectionner…";

    private readonly IUtilisateurRepository _serviceUtilisateurs;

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

    /// <summary>Mot de passe (AJOUTÉ, absent de la maquette d'origine) :
    /// EXIGÉ par CreerUtilisateurValidator, 12 caractères minimum.</summary>
    [ObservableProperty]
    public partial string MotDePasse { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? MotDePasseErreur { get; set; }

    /// <summary>Téléphone (utilisateurs-nouveau.html:98-100) : purement local,
    /// ne dépend d'aucun endpoint absent — CreerUtilisateurApiRequest ne le
    /// connaît pas encore, mais rien ne justifie de retirer le champ pour
    /// autant (même raisonnement que LieuNaissance/EtablissementPrecedent
    /// dans ElevesNouveauViewModel, 6a78c5f).</summary>
    [ObservableProperty]
    public partial string Telephone { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Email { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? EmailErreur { get; set; }

    // ---------- Rôles et accès (utilisateurs-nouveau.html:119-151) ----------
    //
    // Groupe ENTIER restauré, purement local (aucune Api ne les expose
    // encore, voir le commentaire de tête ci-dessus) : visible, interactif,
    // toujours validé au submit comme dans la maquette d'origine — mais
    // jamais envoyé dans CreerUtilisateurApiRequest.

    /// <summary>Les 10 cases "Rôles" (:126-135), dans leur ordre d'affichage
    /// fixe — cet ordre sert aussi à reconstruire RolesPrincipauxDisponibles
    /// (brief D4 : "en itérant sur TOUTES les 10 cases dans leur ordre
    /// d'affichage fixe, pas l'ordre de cochage").</summary>
    public ObservableCollection<RoleOption> RolesDisponibles { get; } =
    [
        new("Directeur / Proviseur / Censeur"),
        new("Directeur des études"),
        new("Surveillant général"),
        new("Secrétaire / Agent d'accueil"),
        new("Comptable / Économe"),
        new("Enseignant"),
        new("Élève"),
        new("Parent / Tuteur"),
        new("Responsable des stages"),
        new("Responsable informatique"),
    ];

    [ObservableProperty]
    public partial string? RolesErreur { get; set; }

    /// <summary>Contenu du ComboBox "Rôle principal" (:141-150), recalculé en
    /// intégralité par <see cref="SynchroniserRolePrincipal"/> à chaque
    /// changement de <see cref="RoleOption.EstCoche"/>. Contient toujours au
    /// moins un élément (jamais vide) : soit le seul placeholder
    /// "Cochez au moins un rôle" (aucune case cochée), soit "Sélectionner…"
    /// suivi des libellés cochés.</summary>
    public ObservableCollection<string> RolesPrincipauxDisponibles { get; } = [PlaceholderAucunRole];

    [ObservableProperty]
    public partial string? RolePrincipalSelectionne { get; set; } = PlaceholderAucunRole;

    /// <summary>IsEnabled du ComboBox (:144, disabled tant qu'aucun rôle
    /// n'est coché).</summary>
    [ObservableProperty]
    public partial bool RolePrincipalActif { get; set; }

    // ---------- Barre d'action (utilisateurs-nouveau.html:188-194) ----------

    [ObservableProperty]
    public partial bool EstEnvoiEnCours { get; set; }

    [ObservableProperty]
    public partial string StatutFormulaire { get; set; } = "Aucune modification enregistrée";

    public UtilisateursNouveauViewModel() : this(ConteneurApplication.Fournisseur.GetRequiredService<IUtilisateurRepository>())
    {
    }

    public UtilisateursNouveauViewModel(IUtilisateurRepository serviceUtilisateurs)
    {
        _serviceUtilisateurs = serviceUtilisateurs;

        foreach (var role in RolesDisponibles)
        {
            role.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName != nameof(RoleOption.EstCoche)) return;
                MarquerModifie();
                SynchroniserRolePrincipal();
            };
        }
    }

    // ---------- markDirty (utilisateurs-nouveau.html:248-250) ----------

    partial void OnTelephoneChanged(string value) => MarquerModifie();
    partial void OnEmailChanged(string value) => MarquerModifie();
    partial void OnMotDePasseChanged(string value) => MarquerModifie();
    partial void OnRolePrincipalSelectionneChanged(string? value) => MarquerModifie();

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
    /// syncRolePrincipal (utilisateurs-nouveau.html:276-301), reproduite ligne
    /// par ligne — voir le brief D4 pour l'algorithme détaillé. Appelée à
    /// chaque changement de <see cref="RoleOption.EstCoche"/> sur n'importe
    /// laquelle des 10 cases (abonnement posé dans le constructeur).
    /// Purement local : ce résultat n'est jamais envoyé à l'Api.
    /// </summary>
    private void SynchroniserRolePrincipal()
    {
        var coches = RolesDisponibles.Where(r => r.EstCoche).ToList();
        var selectionActuelle = RolePrincipalSelectionne;

        RolesPrincipauxDisponibles.Clear();

        // Aucune case cochée (:280-286) : un seul placeholder, ComboBox
        // désactivé, sélection vidée de tout rôle réel.
        if (coches.Count == 0)
        {
            RolesPrincipauxDisponibles.Add(PlaceholderAucunRole);
            RolePrincipalActif = false;
            RolePrincipalSelectionne = PlaceholderAucunRole;
            return;
        }

        // Au moins une case cochée (:287-295) : ComboBox actif, la liste
        // commence TOUJOURS par le placeholder "Sélectionner…" avant les
        // libellés cochés, dans leur ordre d'affichage fixe (celui de
        // RolesDisponibles, pas l'ordre de cochage).
        RolePrincipalActif = true;
        RolesPrincipauxDisponibles.Add(PlaceholderSelection);
        foreach (var role in coches) RolesPrincipauxDisponibles.Add(role.Libelle);

        // Conservation/reset de la sélection (:296-300), dans cet ordre exact :
        //   1. La sélection actuelle correspond encore à un rôle coché -> la
        //      conserver telle quelle.
        if (selectionActuelle is not null && coches.Any(r => r.Libelle == selectionActuelle))
        {
            RolePrincipalSelectionne = selectionActuelle;
        }
        //   2. Sinon, exactement une case cochée -> la sélectionner
        //      automatiquement.
        else if (coches.Count == 1)
        {
            RolePrincipalSelectionne = coches[0].Libelle;
        }
        //   3. Sinon -> retombe sur le placeholder "Sélectionner…" (le JS ne
        //      fait RIEN dans ce cas ; le <select> reconstruit affiche déjà
        //      son premier <option>, le placeholder, comme sélection par
        //      défaut du navigateur — reproduit ici en l'assignant
        //      explicitement, ComboBox n'ayant pas cet auto-sélection
        //      implicite d'un <select> HTML à option unique restante).
        else
        {
            RolePrincipalSelectionne = PlaceholderSelection;
        }
    }

    /// <summary>
    /// utilisateurs-nouveau.html:312-329 (submit du formulaire) : vide toutes
    /// les erreurs, les recalcule champ par champ (y compris "au moins un
    /// rôle", validation purement locale conservée telle quelle), puis
    /// appelle réellement POST /api/utilisateurs si tout est valide.
    /// Rôle principal N'EST PAS validé ici malgré son astérisque visuel
    /// (:142) — absent du JS source (seuls nom complet, identifiant et "au
    /// moins un rôle" sont vérifiés, :316-326), même limite déjà documentée
    /// pour SexeIndex (ElevesNouveauViewModel) et MatiereIndex
    /// (EnseignantsNouveauViewModel).
    ///
    /// Seuls NomComplet/Identifiant/MotDePasse partent réellement dans la
    /// requête — Téléphone/Email/Rôles restent saisissables (et, pour les
    /// rôles, validés) pour la fidélité de l'écran, mais ne sont jamais
    /// transmis à l'Api (voir le commentaire de tête du fichier).
    /// </summary>
    [RelayCommand]
    private async Task Creer()
    {
        NomCompletErreur = string.IsNullOrWhiteSpace(NomComplet) ? "Le nom complet est obligatoire." : null;
        IdentifiantErreur = string.IsNullOrWhiteSpace(Identifiant) ? "Le nom d'utilisateur est obligatoire." : null;
        MotDePasseErreur = MotDePasse.Length switch
        {
            0 => "Le mot de passe est obligatoire.",
            < 12 => "Le mot de passe doit contenir au moins 12 caractères.",
            _ => null,
        };
        RolesErreur = RolesDisponibles.Any(r => r.EstCoche) ? null : "Cochez au moins un rôle.";

        var email = Email.Trim();
        EmailErreur = email.Length > 0 && !FormatEmailSimple.IsMatch(email) ? "Cette adresse email n'est pas valide." : null;

        if (NomCompletErreur is not null || IdentifiantErreur is not null || MotDePasseErreur is not null
            || RolesErreur is not null || EmailErreur is not null)
        {
            // utilisateurs-nouveau.html:328 : apostrophe typographique '’', pas '.
            StatutFormulaire = "Corrigez les champs en rouge avant d’enregistrer";
            return;
        }

        EstEnvoiEnCours = true;
        StatutFormulaire = "Enregistrement…";
        try
        {
            var requete = new CreerUtilisateurApiRequest(Identifiant, MotDePasse, NomComplet);
            await _serviceUtilisateurs.CreerUtilisateurAsync(requete, CancellationToken.None);

            NomComplet = string.Empty;
            Identifiant = string.Empty;
            MotDePasse = string.Empty;
            Telephone = string.Empty;
            Email = string.Empty;
            foreach (var role in RolesDisponibles) role.EstCoche = false;
            _identifiantModifieManuel = false;
            StatutFormulaire = "Utilisateur créé avec succès.";
        }
        catch (AppelApiEchoueException ex)
        {
            StatutFormulaire = ex.Message;
        }
        catch (DomainException ex)
        {
            StatutFormulaire = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            StatutFormulaire = TraducteurErreurs.VersMessageHumain(ex);
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException)
        {
            StatutFormulaire = "Ce nom d'utilisateur est déjà utilisé.";
        }
        finally
        {
            EstEnvoiEnCours = false;
        }
    }
}
