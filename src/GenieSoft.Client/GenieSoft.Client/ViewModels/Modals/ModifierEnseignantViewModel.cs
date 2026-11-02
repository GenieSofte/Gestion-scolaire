using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Enseignants;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>
/// Modale "Modifier un enseignant" (2026-09-20, même gabarit que
/// ModifierClasseView). Le statut Actif/Inactif n'est PAS éditable ici — voir
/// EnseignantsListeViewModel.DesactiverAsync/ActiverAsync, action dédiée et
/// distincte d'une simple modification de profil (même distinction que
/// Classe.Modifier côté domaine). Le Code enseignant n'est pas non plus
/// éditable : immuable après création, même posture que le Matricule élève
/// (ModifierEleveViewModel) — affiché en lecture seule pour contexte.
///
/// Revue d'équipe du 2026-10-04 (RAPPORT.md §42, même rigueur que
/// ModifierEleveViewModel — §39.16) qui corrige les lacunes constatées :
/// - Email et Matières enseignées (ajoutés au Domaine le 2026-10-04, §41)
///   étaient saisis à la création mais jamais modifiables depuis cette
///   modale — <see cref="MatieresDisponibles"/> (cases à cocher, même idiome
///   qu'EnseignantsNouveauViewModel) et <see cref="Email"/> comblent ce vide.
///   Zéro risque serveur : ModifierEnseignantCommand/ServiceEnseignantsLocal
///   acceptent déjà ces deux champs depuis §41.
/// - Validation vivante (Valider* centralisés, appelés par chaque On*Changed
///   ET par EnregistrerAsync) — avant cette revue, les erreurs n'étaient
///   recalculées qu'au clic sur "Enregistrer les modifications".
/// - Bornes alignées sur ModifierEnseignantValidator (serveur) : Prénom/Nom
///   ≤100, Téléphone ≤30, Qualification/Spécialité/Email ≤150 — aucune ne
///   préexistait côté client.
/// - "Sexe" devient un ComboBox à 2 choix fixes (Féminin/Masculin/aucun) au
///   lieu d'un TextBox libre : supprime une surface de validation entière,
///   aligne cet écran sur ModifierEleveViewModel/EnseignantsNouveauViewModel.
///   Une valeur historique hors de ces deux choix retombe sur "aucun".
/// - Message d'échec personnalisé : "Impossible de modifier {Prénom Nom} :
///   {raison}" au lieu du texte brut de l'exception seul.
/// - Statut vide (aucun statut d'enseignant configuré) signalé explicitement
///   au lieu d'un "obligatoire" sans issue.
/// </summary>
public sealed partial class ModifierEnseignantViewModel : ModalViewModelBase<bool>
{
    private static readonly Regex FormatEmailSimple = new(@"^\S+@\S+\.\S+$", RegexOptions.Compiled);

    private readonly EnseignantLigne _enseignant;
    private readonly IEnseignantRepository _serviceEnseignants;
    private readonly IMatiereRepository _serviceMatieres;

    public IReadOnlyList<StatutEnseignantApiDto> StatutsDisponibles { get; }

    /// <summary>Affiché en lecture seule pour contexte : immuable après
    /// création, même posture que le Matricule élève.</summary>
    public string CodeEnseignantAffiche => string.IsNullOrWhiteSpace(_enseignant.CodeEnseignant) ? "—" : _enseignant.CodeEnseignant;

    /// <summary>Matières de l'établissement (GET /api/matieres), pour les
    /// cases à cocher "Matières enseignées" — pré-cochées selon
    /// <see cref="EnseignantLigne.MatiereIds"/>.</summary>
    public ObservableCollection<MatiereOption> MatieresDisponibles { get; } = [];

    [ObservableProperty]
    public partial bool EstChargementMatieres { get; set; } = true;

    /// <summary>Vrai seulement si la liste des matières a bien été lue. Sinon (lecture en cours ou en échec), l'enregistrement n'envoie AUCUNE liste de matières : les matières actuelles de
    /// l'enseignant restent inchangées. Avant, une liste vide était envoyée et effaçait toutes ses matières (RAPPORT.md §108, défaut découvert à l'audit).</summary>
    private bool _matieresChargees;

    /// <summary>Message quand la liste des matières n'a pas pu être lue (le reste du formulaire reste utilisable).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AUnMessageMatieres))]
    public partial string? MessageMatieres { get; set; }

    public bool AUnMessageMatieres => MessageMatieres is not null;

    [ObservableProperty]
    public partial string Prenom { get; set; }

    [ObservableProperty]
    public partial string? PrenomErreur { get; set; }

    [ObservableProperty]
    public partial string Nom { get; set; }

    [ObservableProperty]
    public partial string? NomErreur { get; set; }

    [ObservableProperty]
    public partial StatutEnseignantApiDto? StatutSelectionne { get; set; }

    [ObservableProperty]
    public partial string? StatutErreur { get; set; }

    /// <summary>0=Féminin, 1=Masculin, -1=aucun — même correspondance directe
    /// qu'EnseignantsNouveauViewModel.SexeIndex/ModifierEleveViewModel.SexeIndex.
    /// Une valeur historique hors de ces deux choix (saisie libre d'avant
    /// cette revue) retombe sur "aucun" plutôt que de deviner.</summary>
    [ObservableProperty]
    public partial int SexeIndex { get; set; }

    [ObservableProperty]
    public partial string Telephone { get; set; }

    [ObservableProperty]
    public partial string? TelephoneErreur { get; set; }

    [ObservableProperty]
    public partial string Qualification { get; set; }

    [ObservableProperty]
    public partial string? QualificationErreur { get; set; }

    [ObservableProperty]
    public partial string Specialite { get; set; }

    [ObservableProperty]
    public partial string? SpecialiteErreur { get; set; }

    [ObservableProperty]
    public partial string Email { get; set; }

    [ObservableProperty]
    public partial string? EmailErreur { get; set; }

    [ObservableProperty]
    public partial string NumeroCarteIdentite { get; set; }

    [ObservableProperty]
    public partial string? NumeroCarteIdentiteErreur { get; set; }

    /// <summary>Lié à un NumericUpDown borné de 0 à <see cref="GenieSoft.Domain.Entities.Enseignant.AnneesExperienceMax"/> ; vide = non renseigné.</summary>
    [ObservableProperty]
    public partial decimal? AnneesExperience { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    partial void OnPrenomChanged(string value) => ValiderPrenom();
    partial void OnNomChanged(string value) => ValiderNom();
    partial void OnStatutSelectionneChanged(StatutEnseignantApiDto? value) => ValiderStatut();
    partial void OnTelephoneChanged(string value) => ValiderTelephone();
    partial void OnQualificationChanged(string value) => ValiderQualification();
    partial void OnSpecialiteChanged(string value) => ValiderSpecialite();
    partial void OnEmailChanged(string value) => ValiderEmail();
    partial void OnNumeroCarteIdentiteChanged(string value) => ValiderNumeroCarteIdentite();

    private void ValiderPrenom() =>
        PrenomErreur = string.IsNullOrWhiteSpace(Prenom) ? "Le prénom est obligatoire."
            : Prenom.Trim().Length > 100 ? "Le prénom ne doit pas dépasser 100 caractères."
            : null;

    private void ValiderNom() =>
        NomErreur = string.IsNullOrWhiteSpace(Nom) ? "Le nom est obligatoire."
            : Nom.Trim().Length > 100 ? "Le nom ne doit pas dépasser 100 caractères."
            : null;

    /// <summary>Si aucun statut d'enseignant n'est configuré pour
    /// l'établissement, le signale explicitement plutôt qu'un "obligatoire"
    /// sans issue — l'utilisateur doit savoir où aller en créer un.</summary>
    private void ValiderStatut() =>
        StatutErreur = StatutsDisponibles.Count == 0
            ? "Aucun statut d'enseignant configuré — rendez-vous dans Paramètres > Académique pour en créer un."
            : StatutSelectionne is null ? "Le statut est obligatoire." : null;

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

    public ModifierEnseignantViewModel(
        EnseignantLigne enseignant, IReadOnlyList<StatutEnseignantApiDto> statutsDisponibles,
        IEnseignantRepository serviceEnseignants, IMatiereRepository serviceMatieres)
    {
        _enseignant = enseignant;
        _serviceEnseignants = serviceEnseignants;
        _serviceMatieres = serviceMatieres;
        StatutsDisponibles = statutsDisponibles;

        Prenom = enseignant.Prenom;
        Nom = enseignant.NomFamille;
        StatutSelectionne = statutsDisponibles.FirstOrDefault(s => s.Id == enseignant.StatutEnseignantId);
        SexeIndex = enseignant.Sexe switch { "Féminin" => 0, "Masculin" => 1, _ => -1 };
        Telephone = enseignant.Telephone ?? string.Empty;
        Qualification = enseignant.Qualification ?? string.Empty;
        Specialite = enseignant.Specialite ?? string.Empty;
        Email = enseignant.Email ?? string.Empty;
        NumeroCarteIdentite = enseignant.NumeroCarteIdentite ?? string.Empty;
        AnneesExperience = enseignant.AnneesExperience;

        _ = ChargerMatieresAsync();
    }

    /// <summary>Charge les matières réelles de l'établissement, puis
    /// pré-coche celles déjà enseignées par cet enseignant
    /// (<see cref="EnseignantLigne.MatiereIds"/>). Échec silencieux
    /// (facultatif) : l'absence de matières ne doit pas empêcher la
    /// modification des autres champs, même raisonnement qu'EnseignantsNouveauViewModel.</summary>
    private async Task ChargerMatieresAsync()
    {
        EstChargementMatieres = true;
        try
        {
            var matieres = await _serviceMatieres.ObtenirMatieresAsync(CancellationToken.None);
            MatieresDisponibles.Clear();
            // !EstSupprime (Point 10.1 de l'audit, 2026-10-19) : même raisonnement
            // qu'EnseignantsNouveauViewModel — une matière archivée disparaît de la case à
            // cocher (même si cet enseignant l'enseignait déjà), cohérent avec le reste de
            // l'application où un élément archivé disparaît des listes de sélection.
            foreach (var matiere in matieres.Where(m => !m.EstSupprime))
                MatieresDisponibles.Add(new MatiereOption(matiere.Id, matiere.Nom) { EstCoche = _enseignant.MatiereIds.Contains(matiere.Id) });
            _matieresChargees = true;
        }
        catch (Exception)
        {
            // Facultatif : le reste du formulaire reste utilisable, mais l'utilisateur est prévenu et les matières actuelles ne sont pas touchées à l'enregistrement.
            MessageMatieres = "La liste des matières n'a pas pu être chargée : les matières enseignées actuelles de cet enseignant resteront inchangées.";
        }
        finally
        {
            EstChargementMatieres = false;
        }
    }

    [RelayCommand]
    private async Task EnregistrerAsync()
    {
        ValiderPrenom();
        ValiderNom();
        ValiderStatut();
        ValiderTelephone();
        ValiderQualification();
        ValiderSpecialite();
        ValiderEmail();
        ValiderNumeroCarteIdentite();

        if (PrenomErreur is not null || NomErreur is not null || StatutErreur is not null || TelephoneErreur is not null
            || QualificationErreur is not null || SpecialiteErreur is not null || EmailErreur is not null || NumeroCarteIdentiteErreur is not null)
        {
            return;
        }

        var sexe = SexeIndex switch
        {
            0 => "Féminin",
            1 => "Masculin",
            _ => null,
        };
        var email = string.IsNullOrWhiteSpace(Email) ? null : Email.Trim();
        // null = « ne pas toucher aux matières » (liste pas encore lue ou lecture en échec) ; une liste vide, elle, retire toutes les matières.
        List<Guid>? matiereIds = _matieresChargees ? MatieresDisponibles.Where(m => m.EstCoche).Select(m => m.Id).ToList() : null;
        var nomComplet = $"{Prenom} {Nom}";

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _serviceEnseignants.ModifierEnseignantAsync(
                _enseignant.Id,
                new ModifierEnseignantApiRequest(
                    Prenom, Nom, StatutSelectionne!.Id, sexe,
                    string.IsNullOrWhiteSpace(Telephone) ? null : Telephone.Trim(),
                    string.IsNullOrWhiteSpace(Qualification) ? null : Qualification.Trim(),
                    string.IsNullOrWhiteSpace(Specialite) ? null : Specialite.Trim(),
                    email, matiereIds,
                    string.IsNullOrWhiteSpace(NumeroCarteIdentite) ? null : NumeroCarteIdentite.Trim(),
                    AnneesExperience is { } annees ? decimal.ToInt32(annees) : null),
                CancellationToken.None);

            Fermer(true);
        }
        catch (Exception ex) when (ex is DomainException or AppelApiEchoueException)
        {
            // Ces deux exceptions portent un message écrit pour l'utilisateur (droit refusé, enseignant introuvable, règle du domaine…).
            MessageErreur = $"Impossible de modifier {nomComplet} : {ex.Message}";
        }
        catch (Exception)
        {
            // Toute autre panne (base locale, réseau) : jamais son texte technique. Rien n'a été enregistré.
            MessageErreur = $"La modification de {nomComplet} n'a pas abouti. Aucune modification n'a été enregistrée. Réessayez.";
        }
        finally
        {
            EstEnCours = false;
        }
    }

    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnCours) Fermer(false);
    }
}
