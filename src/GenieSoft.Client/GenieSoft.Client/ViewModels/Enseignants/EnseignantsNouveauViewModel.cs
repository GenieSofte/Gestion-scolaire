using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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

namespace GenieSoft.Client.ViewModels.Enseignants;

/// <summary>
/// Alimente EnseignantsNouveauView : le formulaire d'ajout d'un nouvel
/// enseignant, appelant réellement POST /api/enseignants — fusion du câblage
/// Api de l'ami avec la fidélité de transcription d'origine
/// (enseignants-nouveau.html, 248 lignes).
///
/// Statut est chargé depuis GET /api/statuts-enseignants (remplace le
/// ComboBox Titulaire/Vacataire codé en dur de la maquette d'origine, même
/// raisonnement qu'ElevesNouveauViewModel.StatutSelectionne, Phase C).
///
/// Ce qui a été RESTAURÉ après le premier câblage de l'ami (qui les avait
/// retirés en même temps que les options en dur) :
/// - "Matière principale" : ne correspond à aucun champ de
///   CreerEnseignantApiRequest (l'affectation d'une matière à un enseignant
///   est un appel Api distinct, pas encore orchestré depuis cet écran) —
///   conservée VISIBLE et sélectionnable, mais désormais chargée depuis les
///   vraies matières de l'établissement (GET /api/matieres via
///   <see cref="ServiceMatieres"/>) plutôt que les 10 options en dur de la
///   maquette, avec un texte d'aide expliquant qu'elle n'est pas encore
///   envoyée.
/// - "Email" : CreerEnseignantApiRequest n'a pas de champ Email (l'entité
///   Enseignant n'en porte pas du tout côté backend, voir
///   ServiceEnseignants.cs) — conservé VISIBLE et saisissable, toujours
///   validé localement (même regex qu'avant), mais explicitement non envoyé,
///   avec un texte d'aide. Ni l'un ni l'autre n'est supprimé silencieusement,
///   même patron que la carte "Tuteur principal" d'ElevesNouveauView (Phase
///   C, commit 6a78c5f).
/// </summary>
public partial class EnseignantsNouveauViewModel : ViewModelBase
{
    /// <summary>enseignants-nouveau.html:235 : même format d'email simple
    /// qu'ElevesNouveauViewModel.FormatEmailSimple — la maquette source ne
    /// valide en réalité que les champs obligatoires (prénom, nom, statut,
    /// requiredFields:213) : la validation d'email non vide est ajoutée ici
    /// par cohérence avec le patron déjà établi pour Élèves (brief D1,
    /// "Écran 3"), pas parce qu'enseignants-nouveau.html le ferait
    /// lui-même. Reste appliquée même si Email n'est plus envoyé à l'Api :
    /// la fidélité de saisie ne dépend pas de ce qui part réellement dans la
    /// requête.</summary>
    private static readonly Regex FormatEmailSimple = new(@"^\S+@\S+\.\S+$", RegexOptions.Compiled);

    private readonly IEnseignantRepository _serviceEnseignants;
    private readonly IStatutEnseignantRepository _serviceStatutsEnseignants;
    private readonly IMatiereRepository _serviceMatieres;

    /// <summary>Fil d'Ariane (enseignants-nouveau.html:79-83).</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } =
    [
        new("Enseignants", false),
        new("Nouvel enseignant", true),
    ];

    public ObservableCollection<StatutEnseignantApiDto> StatutsDisponibles { get; } = [];

    [ObservableProperty]
    public partial bool EstChargementStatuts { get; set; } = true;

    /// <summary>Matières de l'établissement (GET /api/matieres), pour le
    /// ComboBox "Matière principale" restauré ci-dessous — non chargées avant
    /// ce câblage (10 options en dur dans la maquette d'origine).</summary>
    public ObservableCollection<MatiereApiDto> MatieresDisponibles { get; } = [];

    [ObservableProperty]
    public partial bool EstChargementMatieres { get; set; } = true;

    [ObservableProperty]
    public partial bool EstEnvoiEnCours { get; set; }

    // ---------- Identité et affectation (enseignants-nouveau.html:93-146) ----------

    [ObservableProperty]
    public partial string Prenom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? PrenomErreur { get; set; }

    [ObservableProperty]
    public partial string Nom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NomErreur { get; set; }

    /// <summary>Matière principale (:106-124), restaurée : facultative,
    /// aucune Error liée (même statut facultatif qu'avant le câblage), et
    /// délibérément non envoyée à POST /api/enseignants (voir le commentaire
    /// de tête).</summary>
    [ObservableProperty]
    public partial MatiereApiDto? MatiereSelectionnee { get; set; }

    /// <summary>Statut (:125-136). Contrairement à Matière, CE champ fait
    /// bien partie de requiredFields (:213) : validé ci-dessous. Chargé
    /// depuis GET /api/statuts-enseignants plutôt que les deux ComboBoxItem
    /// "Titulaire"/"Vacataire" de la maquette d'origine.</summary>
    [ObservableProperty]
    public partial StatutEnseignantApiDto? StatutSelectionne { get; set; }

    [ObservableProperty]
    public partial string? StatutErreur { get; set; }

    /// <summary>Téléphone (:138-140) : facultatif, aucune Error liée. Envoyé
    /// à l'Api (CreerEnseignantApiRequest.Telephone).</summary>
    [ObservableProperty]
    public partial string Telephone { get; set; } = string.Empty;

    /// <summary>Email (:141-143), restaurée : facultatif, toujours validé
    /// localement si non vide, mais délibérément non envoyé à l'Api (voir le
    /// commentaire de tête).</summary>
    [ObservableProperty]
    public partial string Email { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? EmailErreur { get; set; }

    // ---------- Barre d'action (enseignants-nouveau.html:152-158) ----------

    [ObservableProperty]
    public partial string StatutFormulaire { get; set; } = "Aucune modification enregistrée";

    // ---------- markDirty (enseignants-nouveau.html:215-217) ----------
    // Même patron qu'ElevesNouveauViewModel/EnseignantsListeViewModel : un
    // partial void On<Propriete>Changed par champ de saisie, chacun appelant
    // MarquerModifie().

    partial void OnPrenomChanged(string value) => MarquerModifie();
    partial void OnNomChanged(string value) => MarquerModifie();
    partial void OnMatiereSelectionneeChanged(MatiereApiDto? value) => MarquerModifie();
    partial void OnStatutSelectionneChanged(StatutEnseignantApiDto? value) => MarquerModifie();
    partial void OnTelephoneChanged(string value) => MarquerModifie();
    partial void OnEmailChanged(string value) => MarquerModifie();

    private void MarquerModifie() => StatutFormulaire = "Modifications non enregistrées";

    public EnseignantsNouveauViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IEnseignantRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IStatutEnseignantRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IMatiereRepository>())
    {
    }

    public EnseignantsNouveauViewModel(
        IEnseignantRepository serviceEnseignants,
        IStatutEnseignantRepository serviceStatutsEnseignants,
        IMatiereRepository serviceMatieres)
    {
        _serviceEnseignants = serviceEnseignants;
        _serviceStatutsEnseignants = serviceStatutsEnseignants;
        _serviceMatieres = serviceMatieres;
        _ = ChargerStatutsAsync();
        _ = ChargerMatieresAsync();
    }

    private async Task ChargerStatutsAsync()
    {
        EstChargementStatuts = true;

        if (!SessionUtilisateur.EstConnecte)
        {
            StatutFormulaire = "Vous devez être connecté pour ajouter un enseignant.";
            EstChargementStatuts = false;
            return;
        }

        try
        {
            var statuts = await _serviceStatutsEnseignants.ObtenirStatutsEnseignantsAsync(CancellationToken.None);
            StatutsDisponibles.Clear();
            foreach (var statut in statuts) StatutsDisponibles.Add(statut);
        }
        catch (AppelApiEchoueException ex)
        {
            StatutFormulaire = $"Impossible de charger les statuts d'enseignant : {ex.Message}";
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            StatutFormulaire = $"Impossible de charger les statuts d'enseignant : {TraducteurErreurs.VersMessageHumain(ex)}";
        }
        finally
        {
            EstChargementStatuts = false;
        }
    }

    /// <summary>Charge les matières réelles de l'établissement pour le
    /// ComboBox "Matière principale" restauré. Échec silencieux côté
    /// StatutFormulaire (n'écrase pas un message d'erreur de statuts plus
    /// bloquant) : Matière reste facultative, un ComboBox vide n'empêche pas
    /// la création de l'enseignant.</summary>
    private async Task ChargerMatieresAsync()
    {
        EstChargementMatieres = true;

        if (!SessionUtilisateur.EstConnecte)
        {
            EstChargementMatieres = false;
            return;
        }

        try
        {
            var matieres = await _serviceMatieres.ObtenirMatieresAsync(CancellationToken.None);
            MatieresDisponibles.Clear();
            foreach (var matiere in matieres) MatieresDisponibles.Add(matiere);
        }
        catch (AppelApiEchoueException)
        {
            // Facultatif : une erreur ici ne bloque pas le formulaire, voir le commentaire ci-dessus.
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            // Facultatif : une erreur ici ne bloque pas le formulaire, voir le commentaire ci-dessus.
        }
        finally
        {
            EstChargementMatieres = false;
        }
    }

    /// <summary>
    /// enseignants-nouveau.html:226-244 (submit du formulaire) : vide toutes
    /// les erreurs, les recalcule champ par champ, puis appelle réellement
    /// POST /api/enseignants si tout est valide. Seuls les champs que l'Api
    /// accepte aujourd'hui (Prenom/Nom/Statut/Telephone) sont envoyés dans la
    /// requête — Matière/Email restent saisissables pour la fidélité de
    /// l'écran mais ne bloquent jamais la soumission et ne partent jamais
    /// dans la requête (voir le commentaire de tête de cette classe).
    /// </summary>
    [RelayCommand]
    private async Task Ajouter()
    {
        PrenomErreur = string.IsNullOrWhiteSpace(Prenom) ? "Le prénom est obligatoire." : null;
        NomErreur = string.IsNullOrWhiteSpace(Nom) ? "Le nom est obligatoire." : null;
        StatutErreur = StatutSelectionne is null ? "Le statut est obligatoire." : null;

        var email = Email.Trim();
        EmailErreur = email.Length > 0 && !FormatEmailSimple.IsMatch(email)
            ? "Cette adresse email n'est pas valide."
            : null;

        if (PrenomErreur is not null || NomErreur is not null || StatutErreur is not null || EmailErreur is not null)
        {
            StatutFormulaire = "Corrigez les champs en rouge avant d’enregistrer";
            return;
        }

        var telephone = string.IsNullOrWhiteSpace(Telephone) ? null : Telephone.Trim();

        EstEnvoiEnCours = true;
        StatutFormulaire = "Enregistrement…";
        try
        {
            var requete = new CreerEnseignantApiRequest(
                Prenom, Nom, StatutSelectionne!.Id,
                CodeEnseignant: null, Sexe: null, Telephone: telephone, Qualification: null, Specialite: null);
            await _serviceEnseignants.CreerEnseignantAsync(requete, CancellationToken.None);

            Prenom = string.Empty;
            Nom = string.Empty;
            MatiereSelectionnee = null;
            StatutSelectionne = null;
            Telephone = string.Empty;
            Email = string.Empty;
            StatutFormulaire = "Enseignant ajouté avec succès.";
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
        finally
        {
            EstEnvoiEnCours = false;
        }
    }
}
