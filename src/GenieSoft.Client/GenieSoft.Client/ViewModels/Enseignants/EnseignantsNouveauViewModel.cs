using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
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
/// enseignant, appelant réellement POST /api/enseignants.
///
/// Revue d'équipe du 2026-10-04 (audit "équipe pluridisciplinaire") qui
/// corrige 6 lacunes constatées sur cet écran :
/// - "Matière principale" (ComboBox à sélection unique, jamais envoyée) est
///   remplacée par "Matières enseignées" — plusieurs matières cochables
///   (<see cref="MatieresDisponibles"/>, idiome RoleOption/EstCoche), un
///   profil général indépendant de toute classe/année scolaire (nouvelle
///   table EnseignantMatiere, Domain) — RÉELLEMENT envoyé à la création.
/// - "Email" devient réellement persisté (nouvelle colonne Enseignant.Email,
///   Domain) au lieu d'être validé localement puis jeté.
/// - "Annuler" navigue réellement vers la liste (IDemandeNavigation), même
///   patron qu'ElevesNouveauViewModel.
/// - Validation vivante sur tous les champs (recalculée à chaque frappe, pas
///   seulement au clic sur "Ajouter"), bornes alignées sur
///   CreerEnseignantValidator (serveur) : Prénom/Nom ≤100, Code ≤50,
///   Téléphone ≤30, Qualification/Spécialité ≤100, Email ≤150.
/// - Code enseignant, Sexe (sélecteur fixe, jamais de texte libre — cohérent
///   avec ElevesNouveauViewModel.SexeIndex), Qualification et Spécialité
///   ajoutés au formulaire : un enseignant complet dès la création, sans
///   détour obligatoire par "Modifier" juste après.
/// - Message de succès personnalisé avec le nom de l'enseignant (même
///   patron que RAPPORT.md §39.15 pour Élèves).
///
/// Statut est chargé depuis GET /api/statuts-enseignants (dynamique,
/// configurable par l'établissement via Paramètres > Statuts des
/// enseignants — jamais deux valeurs "Vacataire"/"Permanent" figées dans le
/// code, un établissement doit pouvoir définir ses propres statuts).
/// </summary>
public partial class EnseignantsNouveauViewModel : ViewModelBase, IDemandeNavigation
{
    private static readonly Regex FormatEmailSimple = new(@"^\S+@\S+\.\S+$", RegexOptions.Compiled);

    private readonly IEnseignantRepository _serviceEnseignants;
    private readonly IStatutEnseignantRepository _serviceStatutsEnseignants;
    private readonly IMatiereRepository _serviceMatieres;

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    /// <summary>Fil d'Ariane (enseignants-nouveau.html:79-83).</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } =
    [
        new("Enseignants", false),
        new("Nouvel enseignant", true),
    ];

    public ObservableCollection<StatutEnseignantApiDto> StatutsDisponibles { get; } = [];

    [ObservableProperty]
    public partial bool EstChargementStatuts { get; set; } = true;

    /// <summary>Matières de l'établissement (GET /api/matieres), pour les
    /// cases à cocher "Matières enseignées" — un enseignant peut en cocher
    /// plusieurs (2026-10-04, remplace le ComboBox à sélection unique
    /// précédent, qui n'était jamais envoyé à l'Api).</summary>
    public ObservableCollection<MatiereOption> MatieresDisponibles { get; } = [];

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

    [ObservableProperty]
    public partial string CodeEnseignant { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? CodeEnseignantErreur { get; set; }

    /// <summary>Index sélectionné du ComboBox Sexe (0=Féminin, 1=Masculin,
    /// -1=aucun) — même idiome qu'ElevesNouveauViewModel.SexeIndex, jamais de
    /// champ texte libre pour cette donnée.</summary>
    [ObservableProperty]
    public partial int SexeIndex { get; set; } = -1;

    [ObservableProperty]
    public partial StatutEnseignantApiDto? StatutSelectionne { get; set; }

    [ObservableProperty]
    public partial string? StatutErreur { get; set; }

    [ObservableProperty]
    public partial string Telephone { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? TelephoneErreur { get; set; }

    [ObservableProperty]
    public partial string Qualification { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? QualificationErreur { get; set; }

    [ObservableProperty]
    public partial string Specialite { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? SpecialiteErreur { get; set; }

    [ObservableProperty]
    public partial string Email { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? EmailErreur { get; set; }

    [ObservableProperty]
    public partial string NumeroCarteIdentite { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NumeroCarteIdentiteErreur { get; set; }

    /// <summary>Lié à un NumericUpDown borné de 0 à <see cref="GenieSoft.Domain.Entities.Enseignant.AnneesExperienceMax"/> ; vide = non renseigné.</summary>
    [ObservableProperty]
    public partial decimal? AnneesExperience { get; set; }

    // ---------- Barre d'action (enseignants-nouveau.html:152-158) ----------

    [ObservableProperty]
    public partial string StatutFormulaire { get; set; } = "Aucune modification enregistrée";

    partial void OnPrenomChanged(string value) { ValiderPrenom(); ApresChangementChamp(); }
    partial void OnNomChanged(string value) { ValiderNom(); ApresChangementChamp(); }
    partial void OnCodeEnseignantChanged(string value) { ValiderCodeEnseignant(); ApresChangementChamp(); }
    partial void OnSexeIndexChanged(int value) => ApresChangementChamp();
    partial void OnStatutSelectionneChanged(StatutEnseignantApiDto? value) { ValiderStatut(); ApresChangementChamp(); }
    partial void OnTelephoneChanged(string value) { ValiderTelephone(); ApresChangementChamp(); }
    partial void OnQualificationChanged(string value) { ValiderQualification(); ApresChangementChamp(); }
    partial void OnSpecialiteChanged(string value) { ValiderSpecialite(); ApresChangementChamp(); }
    partial void OnEmailChanged(string value) { ValiderEmail(); ApresChangementChamp(); }
    partial void OnNumeroCarteIdentiteChanged(string value) { ValiderNumeroCarteIdentite(); ApresChangementChamp(); }
    partial void OnAnneesExperienceChanged(decimal? value) => ApresChangementChamp();

    private void ApresChangementChamp() => StatutFormulaire = "Modifications non enregistrées";

    private void ValiderPrenom() =>
        PrenomErreur = string.IsNullOrWhiteSpace(Prenom) ? "Le prénom est obligatoire."
            : Prenom.Trim().Length > 100 ? "Le prénom ne doit pas dépasser 100 caractères."
            : null;

    private void ValiderNom() =>
        NomErreur = string.IsNullOrWhiteSpace(Nom) ? "Le nom est obligatoire."
            : Nom.Trim().Length > 100 ? "Le nom ne doit pas dépasser 100 caractères."
            : null;

    private void ValiderCodeEnseignant() =>
        CodeEnseignantErreur = CodeEnseignant.Trim().Length > 50 ? "Le code enseignant ne doit pas dépasser 50 caractères." : null;

    private void ValiderStatut() =>
        StatutErreur = StatutSelectionne is null ? "Le statut est obligatoire." : null;

    private void ValiderTelephone() =>
        TelephoneErreur = Telephone.Trim().Length > 30 ? "Le téléphone ne doit pas dépasser 30 caractères." : null;

    private void ValiderQualification() =>
        QualificationErreur = Qualification.Trim().Length > 100 ? "La qualification ne doit pas dépasser 100 caractères." : null;

    private void ValiderSpecialite() =>
        SpecialiteErreur = Specialite.Trim().Length > 100 ? "La spécialité ne doit pas dépasser 100 caractères." : null;

    private void ValiderNumeroCarteIdentite() =>
        NumeroCarteIdentiteErreur = NumeroCarteIdentite.Trim().Length > 50 ? "Le numéro de carte d'identité ne doit pas dépasser 50 caractères." : null;

    private void ValiderEmail()
    {
        var email = Email.Trim();
        EmailErreur = email.Length == 0 ? null
            : email.Length > 150 ? "L'email ne doit pas dépasser 150 caractères."
            : !FormatEmailSimple.IsMatch(email) ? "Cette adresse email n'est pas valide."
            : null;
    }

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

    /// <summary>Charge les matières réelles de l'établissement pour les cases
    /// à cocher "Matières enseignées". Échec silencieux côté StatutFormulaire
    /// (n'écrase pas un message d'erreur de statuts plus bloquant) :
    /// facultatif, l'absence de matières ne doit pas empêcher la création.</summary>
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
            // !EstSupprime (Point 10.1 de l'audit, 2026-10-19) : une matière archivée ne doit
            // plus être proposable pour une NOUVELLE affectation enseignant.
            foreach (var matiere in matieres.Where(m => !m.EstSupprime)) MatieresDisponibles.Add(new MatiereOption(matiere.Id, matiere.Nom));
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
    /// Vide toutes les erreurs, les recalcule champ par champ, puis appelle
    /// réellement POST /api/enseignants si tout est valide.
    /// </summary>
    [RelayCommand]
    private async Task Ajouter()
    {
        ValiderPrenom();
        ValiderNom();
        ValiderCodeEnseignant();
        ValiderStatut();
        ValiderTelephone();
        ValiderQualification();
        ValiderSpecialite();
        ValiderEmail();
        ValiderNumeroCarteIdentite();

        if (PrenomErreur is not null || NomErreur is not null || CodeEnseignantErreur is not null || StatutErreur is not null
            || TelephoneErreur is not null || QualificationErreur is not null || SpecialiteErreur is not null || EmailErreur is not null
            || NumeroCarteIdentiteErreur is not null)
        {
            StatutFormulaire = "Corrigez les champs en rouge avant d’enregistrer";
            return;
        }

        var sexe = SexeIndex switch
        {
            0 => "Féminin",
            1 => "Masculin",
            _ => null,
        };
        var codeEnseignant = string.IsNullOrWhiteSpace(CodeEnseignant) ? null : CodeEnseignant.Trim();
        var telephone = string.IsNullOrWhiteSpace(Telephone) ? null : Telephone.Trim();
        var qualification = string.IsNullOrWhiteSpace(Qualification) ? null : Qualification.Trim();
        var specialite = string.IsNullOrWhiteSpace(Specialite) ? null : Specialite.Trim();
        var email = string.IsNullOrWhiteSpace(Email) ? null : Email.Trim();
        var numeroCarteIdentite = string.IsNullOrWhiteSpace(NumeroCarteIdentite) ? null : NumeroCarteIdentite.Trim();
        var anneesExperience = AnneesExperience is { } annees ? (int?)decimal.ToInt32(annees) : null;
        var matiereIds = MatieresDisponibles.Where(m => m.EstCoche).Select(m => m.Id).ToList();

        EstEnvoiEnCours = true;
        StatutFormulaire = "Enregistrement…";
        try
        {
            var requete = new CreerEnseignantApiRequest(
                Prenom, Nom, StatutSelectionne!.Id,
                codeEnseignant, sexe, telephone, qualification, specialite, email, matiereIds, numeroCarteIdentite, anneesExperience);
            await _serviceEnseignants.CreerEnseignantAsync(requete, CancellationToken.None);

            // nomComplet capturé AVANT la remise à zéro ci-dessous (même
            // patron que RAPPORT.md §39.15 pour Élèves) : un message
            // générique ne nommait jamais qui venait d'être ajouté.
            var nomComplet = $"{Prenom} {Nom}";

            Prenom = string.Empty;
            Nom = string.Empty;
            CodeEnseignant = string.Empty;
            SexeIndex = -1;
            StatutSelectionne = null;
            Telephone = string.Empty;
            Qualification = string.Empty;
            Specialite = string.Empty;
            Email = string.Empty;
            NumeroCarteIdentite = string.Empty;
            AnneesExperience = null;
            foreach (var matiere in MatieresDisponibles) matiere.EstCoche = false;
            StatutFormulaire = $"{nomComplet} ajouté avec succès."; ServiceNotifications.Instance.Succes(StatutFormulaire);
        }
        catch (AppelApiEchoueException ex)
        {
            StatutFormulaire = ex.Message; ServiceNotifications.Instance.Echec(StatutFormulaire);
        }
        catch (DomainException ex)
        {
            StatutFormulaire = ex.Message; ServiceNotifications.Instance.Echec(StatutFormulaire);
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            StatutFormulaire = TraducteurErreurs.VersMessageHumain(ex); ServiceNotifications.Instance.Echec(StatutFormulaire);
        }
        finally
        {
            EstEnvoiEnCours = false;
        }
    }

    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnvoiEnCours) NavigationDemandee?.Invoke(this, "enseignants");
    }

    /// <summary>Appelé par le code-behind de la vue sur Breadcrumb.MaillonClique
    /// (le maillon "Enseignants", jamais le maillon courant "Nouvel enseignant").</summary>
    public void RetournerVersListe()
    {
        if (!EstEnvoiEnCours) NavigationDemandee?.Invoke(this, "enseignants");
    }
}
