using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Stages;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>
/// Modale de création/modification d'un stage (module Gestion des stages,
/// 2026-09-21, recommandation UX/UI validée). L'élève n'est sélectionnable
/// qu'à la création, parmi les élèves ACTUELLEMENT inscrits dans une classe
/// de filière professionnelle (Classe.TypeEnseignement == Professionnel) —
/// la classe se déduit alors automatiquement de cette inscription, jamais
/// choisie indépendamment (une seule source de vérité). À la modification,
/// élève et classe restent affichés mais figés : Stage.Modifier() côté
/// domaine ne les prend pas en paramètre — attributs structurels, pas
/// descriptifs, même convention que CreneauEdtViewModel/ClasseId.
///
/// Revue d'équipe du 2026-10-05 (RAPPORT.md §47) :
/// - Validation vivante sur tous les champs (recalculée à chaque frappe, pas
///   seulement au clic sur "Enregistrer"), avec une erreur dédiée par champ
///   (Field.Error) plutôt qu'un seul message générique — bornes alignées sur
///   CreerStageValidator/ModifierStageValidator (serveur) :
///   NomEntreprise/NomMaitreStage ≤200, AdresseEntreprise/ThemeStage ≤300,
///   TelephoneMaitreStage ≤30, EmailMaitreStage ≤200 + format, note bornée
///   à [0, NoteSur].
/// - "Note finale" bornée à [0, NoteSur] côté client (garde-fou décidé par
///   l'équipe : Stage.Modifier() l'impose déjà côté domaine, mais seulement
///   après un aller-retour serveur — voir ValiderNoteFinale).
/// - Formulaire entier verrouillé pendant l'envoi (EstEnCours), pas
///   seulement le bouton "Enregistrer".
/// - Message d'échec contextualisé, nommant l'élève/l'entreprise concernée.
/// - Message explicite si aucun élève de filière professionnelle n'a
///   d'inscription active, ou si aucun enseignant actif n'existe — au lieu
///   d'un ComboBox silencieusement vide qui pouvait passer pour un bug.
///
/// Revue d'équipe du 2026-10-05 (RAPPORT.md §50, audit "Modifier un stage") :
/// - "Appréciation" bornée à 2000 caractères (client + <see cref="GenieSoft.Application.Stages.Commands.ModifierStage.ModifierStageValidator"/>)
///   — seul champ sans aucune protection avant cet ajout.
/// - Tuteur pédagogique désactivé depuis la création du stage : réinjecté et
///   labellisé dans la liste au lieu de disparaître silencieusement (voir
///   ChargerAsync).
/// </summary>
public sealed partial class StageViewModel : ModalViewModelBase<bool>
{
    private readonly IStageRepository _serviceStages;
    private readonly IEleveRepository _serviceEleves;
    private readonly IClasseRepository _serviceClasses;
    private readonly IEnseignantRepository _serviceEnseignants;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IAnneeScolaireRepository _serviceAnnees;

    private static readonly Regex FormatEmailSimple = new(@"^\S+@\S+\.\S+$", RegexOptions.Compiled);
    private static readonly Regex FormatTelephoneSimple = new(@"^[0-9+()\-.\s]{6,30}$", RegexOptions.Compiled);

    private readonly StageApiDto? _stageAModifier;
    private IReadOnlyDictionary<Guid, (Guid ClasseId, string ClasseNom, Guid AnneeScolaireId)> _classeParEleve =
        new Dictionary<Guid, (Guid, string, Guid)>();

    public bool EstCreation { get; }
    public string Titre => EstCreation ? "Nouveau stage" : "Modifier le stage";

    /// <summary>Nom de l'élève affiché en lecture seule (les deux modes :
    /// pré-rempli après sélection à la création, transmis directement à la
    /// modification).</summary>
    [ObservableProperty]
    public partial string? EleveNomAffiche { get; set; }

    public string? ClasseNomAffiche { get; private set; }

    public ObservableCollection<OptionNommee> ElevesDisponibles { get; } = [];
    public ObservableCollection<OptionNommee> EnseignantsDisponibles { get; } = [];

    /// <summary>Message explicite si aucun élève de filière professionnelle
    /// n'a d'inscription active (2026-10-05, §47) : évite un ComboBox
    /// silencieusement vide qui pouvait passer pour un bug — même principe
    /// que "Aucun statut d'enseignant configuré…" (ModifierEnseignantViewModel).</summary>
    [ObservableProperty]
    public partial string? AucunEleveEligibleMessage { get; set; }

    [ObservableProperty]
    public partial string? AucunEnseignantEligibleMessage { get; set; }

    [ObservableProperty]
    public partial OptionNommee? EleveSelectionne { get; set; }

    [ObservableProperty]
    public partial string? EleveErreur { get; set; }

    [ObservableProperty]
    public partial OptionNommee? EnseignantTuteurSelectionne { get; set; }

    [ObservableProperty]
    public partial string? EnseignantErreur { get; set; }

    [ObservableProperty]
    public partial string? NomEntreprise { get; set; }

    [ObservableProperty]
    public partial string? NomEntrepriseErreur { get; set; }

    [ObservableProperty]
    public partial string? AdresseEntreprise { get; set; }

    [ObservableProperty]
    public partial string? AdresseEntrepriseErreur { get; set; }

    [ObservableProperty]
    public partial string? ThemeStage { get; set; }

    [ObservableProperty]
    public partial string? ThemeStageErreur { get; set; }

    [ObservableProperty]
    public partial string? NomMaitreStage { get; set; }

    [ObservableProperty]
    public partial string? NomMaitreStageErreur { get; set; }

    [ObservableProperty]
    public partial string? TelephoneMaitreStage { get; set; }

    [ObservableProperty]
    public partial string? TelephoneMaitreStageErreur { get; set; }

    [ObservableProperty]
    public partial string? EmailMaitreStage { get; set; }

    [ObservableProperty]
    public partial string? EmailMaitreStageErreur { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? DateDebut { get; set; }

    [ObservableProperty]
    public partial string? DateDebutErreur { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? DateFin { get; set; }

    [ObservableProperty]
    public partial string? DateFinErreur { get; set; }

    [ObservableProperty]
    public partial string? NoteFinale { get; set; }

    [ObservableProperty]
    public partial string? NoteFinaleErreur { get; set; }

    public decimal NoteSur { get; private set; } = 20;

    [ObservableProperty]
    public partial string? Appreciation { get; set; }

    [ObservableProperty]
    public partial string? AppreciationErreur { get; set; }

    [ObservableProperty]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    partial void OnEnseignantTuteurSelectionneChanged(OptionNommee? value) => ValiderEnseignant();
    partial void OnNomEntrepriseChanged(string? value) => ValiderNomEntreprise();
    partial void OnAdresseEntrepriseChanged(string? value) => ValiderAdresseEntreprise();
    partial void OnThemeStageChanged(string? value) => ValiderThemeStage();
    partial void OnNomMaitreStageChanged(string? value) => ValiderNomMaitreStage();
    partial void OnTelephoneMaitreStageChanged(string? value) => ValiderTelephoneMaitreStage();
    partial void OnEmailMaitreStageChanged(string? value) => ValiderEmailMaitreStage();
    partial void OnDateDebutChanged(DateTimeOffset? value) { ValiderDateDebut(); ValiderDateFin(); }
    partial void OnDateFinChanged(DateTimeOffset? value) => ValiderDateFin();
    partial void OnNoteFinaleChanged(string? value) => ValiderNoteFinale();
    partial void OnAppreciationChanged(string? value) => ValiderAppreciation();

    private void ValiderEleve() =>
        EleveErreur = EstCreation && EleveSelectionne is null ? "Sélectionnez un élève de filière professionnelle." : null;

    private void ValiderEnseignant() =>
        EnseignantErreur = EnseignantTuteurSelectionne is null ? "Le tuteur pédagogique est obligatoire." : null;

    private void ValiderNomEntreprise() =>
        NomEntrepriseErreur = string.IsNullOrWhiteSpace(NomEntreprise) ? "Le nom de l'entreprise est obligatoire."
            : NomEntreprise.Trim().Length > 200 ? "Le nom de l'entreprise ne doit pas dépasser 200 caractères."
            : null;

    private void ValiderAdresseEntreprise() =>
        AdresseEntrepriseErreur = (AdresseEntreprise?.Trim().Length ?? 0) > 300
            ? "L'adresse de l'entreprise ne doit pas dépasser 300 caractères." : null;

    private void ValiderThemeStage() =>
        ThemeStageErreur = string.IsNullOrWhiteSpace(ThemeStage) ? "Le thème du stage est obligatoire."
            : ThemeStage.Trim().Length > 300 ? "Le thème du stage ne doit pas dépasser 300 caractères."
            : null;

    private void ValiderNomMaitreStage() =>
        NomMaitreStageErreur = string.IsNullOrWhiteSpace(NomMaitreStage) ? "Le nom du maître de stage est obligatoire."
            : NomMaitreStage.Trim().Length > 200 ? "Le nom du maître de stage ne doit pas dépasser 200 caractères."
            : null;

    private void ValiderTelephoneMaitreStage()
    {
        var telephone = TelephoneMaitreStage?.Trim() ?? string.Empty;
        TelephoneMaitreStageErreur = telephone.Length == 0 ? null
            : telephone.Length > 30 ? "Le téléphone ne doit pas dépasser 30 caractères."
            : !FormatTelephoneSimple.IsMatch(telephone) ? "Ce numéro de téléphone n'est pas valide."
            : null;
    }

    private void ValiderEmailMaitreStage()
    {
        var email = EmailMaitreStage?.Trim() ?? string.Empty;
        EmailMaitreStageErreur = email.Length == 0 ? null
            : email.Length > 200 ? "L'email ne doit pas dépasser 200 caractères."
            : !FormatEmailSimple.IsMatch(email) ? "Cette adresse email n'est pas valide."
            : null;
    }

    private void ValiderDateDebut() =>
        DateDebutErreur = DateDebut is null ? "La date de début est obligatoire." : null;

    private void ValiderDateFin() =>
        DateFinErreur = DateFin is null ? "La date de fin est obligatoire."
            : DateDebut is not null && DateFin <= DateDebut ? "La date de fin doit être postérieure à la date de début."
            : null;

    /// <summary>Bornée à [0, NoteSur] (2026-10-05, §47) : garde-fou décidé par
    /// l'équipe — Stage.Modifier() impose déjà cette borne côté domaine, mais
    /// seulement après un aller-retour serveur (DomainException).</summary>
    private void ValiderNoteFinale()
    {
        var texte = NoteFinale?.Trim() ?? string.Empty;
        if (texte.Length == 0) { NoteFinaleErreur = null; return; }

        if (!decimal.TryParse(texte, NumberStyles.Number, CultureInfo.CurrentCulture, out var valeur) &&
            !decimal.TryParse(texte, NumberStyles.Number, CultureInfo.InvariantCulture, out valeur))
        {
            NoteFinaleErreur = "La note doit être un nombre.";
            return;
        }

        NoteFinaleErreur = valeur < 0 ? "La note ne peut pas être négative."
            : valeur > NoteSur ? $"La note ne peut pas dépasser le barème ({NoteSur:0.##})."
            : null;
    }

    /// <summary>Bornée à 2000 caractères (2026-10-05, audit §50) : seul champ
    /// de cette modale sans AUCUNE protection avant cet ajout — ni client, ni
    /// FluentValidation serveur, ni domaine (<see cref="GenieSoft.Domain.Entities.Stage.Modifier"/>
    /// assigne directement). Seule la colonne Postgres (StageConfiguration,
    /// HasMaxLength(2000)) existait — insuffisant en hors-ligne : l'écriture
    /// locale SQLite n'a aucune contrainte de longueur, donc un dépassement
    /// ne serait détecté qu'en arrière-plan, lors de la synchronisation,
    /// bien après la frappe et sans lien visible avec elle.</summary>
    private void ValiderAppreciation() =>
        AppreciationErreur = (Appreciation?.Trim().Length ?? 0) > 2000
            ? "L'appréciation ne doit pas dépasser 2000 caractères." : null;

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    /// <summary>Construit la modale en mode CRÉATION.</summary>
    public StageViewModel(
        IEleveRepository serviceEleves, IClasseRepository serviceClasses, IEnseignantRepository serviceEnseignants,
        IInscriptionRepository serviceInscriptions, IAnneeScolaireRepository serviceAnnees, IStageRepository serviceStages)
    {
        _serviceEleves = serviceEleves;
        _serviceClasses = serviceClasses;
        _serviceEnseignants = serviceEnseignants;
        _serviceInscriptions = serviceInscriptions;
        _serviceAnnees = serviceAnnees;
        _serviceStages = serviceStages;

        EstCreation = true;
        DateDebut = DateTimeOffset.Now;
        DateFin = DateTimeOffset.Now.AddDays(28);

        _ = ChargerAsync();
    }

    /// <summary>Construit la modale en mode MODIFICATION.</summary>
    public StageViewModel(
        IEleveRepository serviceEleves, IClasseRepository serviceClasses, IEnseignantRepository serviceEnseignants,
        IInscriptionRepository serviceInscriptions, IAnneeScolaireRepository serviceAnnees, IStageRepository serviceStages,
        StageApiDto stageAModifier, string eleveNomAffiche, string classeNomAffiche)
    {
        _serviceEleves = serviceEleves;
        _serviceClasses = serviceClasses;
        _serviceEnseignants = serviceEnseignants;
        _serviceInscriptions = serviceInscriptions;
        _serviceAnnees = serviceAnnees;
        _serviceStages = serviceStages;

        EstCreation = false;
        _stageAModifier = stageAModifier;
        EleveNomAffiche = eleveNomAffiche;
        ClasseNomAffiche = classeNomAffiche;

        NomEntreprise = stageAModifier.NomEntreprise;
        AdresseEntreprise = stageAModifier.AdresseEntreprise;
        ThemeStage = stageAModifier.ThemeStage;
        NomMaitreStage = stageAModifier.NomMaitreStage;
        TelephoneMaitreStage = stageAModifier.TelephoneMaitreStage;
        EmailMaitreStage = stageAModifier.EmailMaitreStage;
        DateDebut = stageAModifier.DateDebut;
        DateFin = stageAModifier.DateFin;
        NoteSur = stageAModifier.NoteSur;
        NoteFinale = stageAModifier.NoteFinale?.ToString("0.##");
        Appreciation = stageAModifier.Appreciation;

        _ = ChargerAsync();
    }

    private async Task ChargerAsync()
    {
        EstChargement = true;
        MessageErreur = null;

        try
        {
            var ct = CancellationToken.None;
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            var tacheEnseignants = _serviceEnseignants.ObtenirEnseignantsAsync(ct);
            await Task.WhenAll(tacheClasses, tacheEnseignants);

            EnseignantsDisponibles.Clear();
            foreach (var enseignant in tacheEnseignants.Result.Where(e => e.Actif).OrderBy(e => e.Nom))
                EnseignantsDisponibles.Add(new OptionNommee(enseignant.Id, $"{enseignant.Prenom} {enseignant.Nom}"));
            AucunEnseignantEligibleMessage = EnseignantsDisponibles.Count == 0
                ? "Aucun enseignant actif — contactez un administrateur avant d'assigner un tuteur pédagogique." : null;

            if (EstCreation)
            {
                var classesProfessionnelles = tacheClasses.Result
                    .Where(c => c.TypeEnseignement == TypeEnseignementApi.Professionnel)
                    .ToDictionary(c => c.Id, c => c);

                var tacheInscriptions = _serviceInscriptions.ObtenirInscriptionsAsync(ct);
                var tacheEleves = _serviceEleves.ObtenirElevesAsync(ct);
                var tacheAnnees = _serviceAnnees.ObtenirAnneesScolairesAsync(ct);
                await Task.WhenAll(tacheInscriptions, tacheEleves, tacheAnnees);

                var nomsEleves = tacheEleves.Result.ToDictionary(e => e.Id, e => $"{e.Prenom} {e.Nom}");

                // Un élève peut avoir des inscriptions dans plusieurs années scolaires (ex. "2nde Pro"
                // l'an dernier, "1ère Pro" cette année) : on retient celle de l'année la plus récente
                // (DateFin la plus tardive), jamais une inscription arbitraire.
                var dateFinParAnnee = tacheAnnees.Result.ToDictionary(a => a.Id, a => a.DateFin);
                _classeParEleve = tacheInscriptions.Result
                    .Where(i => classesProfessionnelles.ContainsKey(i.ClasseId))
                    .GroupBy(i => i.EleveId)
                    .ToDictionary(
                        g => g.Key,
                        g =>
                        {
                            var inscriptionRecente = g
                                .OrderByDescending(i => dateFinParAnnee.GetValueOrDefault(i.AnneeScolaireId, DateTime.MinValue))
                                .First();
                            return (inscriptionRecente.ClasseId, classesProfessionnelles[inscriptionRecente.ClasseId].Nom, inscriptionRecente.AnneeScolaireId);
                        });

                ElevesDisponibles.Clear();
                foreach (var eleveId in _classeParEleve.Keys.OrderBy(id => nomsEleves.GetValueOrDefault(id, "")))
                    ElevesDisponibles.Add(new OptionNommee(eleveId, nomsEleves.GetValueOrDefault(eleveId, "—")));
                AucunEleveEligibleMessage = ElevesDisponibles.Count == 0
                    ? "Aucun élève de filière professionnelle n'a d'inscription active actuellement." : null;
            }
            else if (_stageAModifier is not null)
            {
                EnseignantTuteurSelectionne = EnseignantsDisponibles.FirstOrDefault(o => o.Id == _stageAModifier.EnseignantTuteurId);

                // Le tuteur assigné à la création a pu être désactivé depuis
                // (audit §50) : il ne figure alors plus dans
                // EnseignantsDisponibles (filtrée aux actifs juste
                // au-dessus), et le ComboBox s'affiche vide sans
                // explication — "Enregistrer" échoue ensuite avec un
                // message trompeur ("obligatoire") qui fait croire à une
                // erreur de saisie. Jamais faire disparaître silencieusement
                // une référence historique (même principe que §46 pour la
                // classe d'origine) : réinjecté en tête, labellisé, plutôt
                // que de bloquer l'utilisateur sans explication.
                if (EnseignantTuteurSelectionne is null)
                {
                    var tuteurInactif = tacheEnseignants.Result.FirstOrDefault(e => e.Id == _stageAModifier.EnseignantTuteurId);
                    if (tuteurInactif is not null)
                    {
                        var option = new OptionNommee(tuteurInactif.Id, $"{tuteurInactif.Prenom} {tuteurInactif.Nom} (inactif — tuteur actuel)");
                        EnseignantsDisponibles.Insert(0, option);
                        EnseignantTuteurSelectionne = option;
                    }
                }
            }
        }
        catch (AppelApiEchoueException ex)
        {
            MessageErreur = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            MessageErreur = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstChargement = false;
        }
    }

    partial void OnEleveSelectionneChanged(OptionNommee? value)
    {
        ValiderEleve();
        if (value is not null && _classeParEleve.TryGetValue(value.Id, out var info))
        {
            EleveNomAffiche = value.Nom;
            ClasseNomAffiche = info.ClasseNom;
        }
        else
        {
            ClasseNomAffiche = null;
        }
        OnPropertyChanged(nameof(ClasseNomAffiche));
    }

    [RelayCommand]
    private async Task EnregistrerAsync()
    {
        MessageErreur = null;

        ValiderEleve();
        ValiderEnseignant();
        ValiderNomEntreprise();
        ValiderAdresseEntreprise();
        ValiderThemeStage();
        ValiderNomMaitreStage();
        ValiderTelephoneMaitreStage();
        ValiderEmailMaitreStage();
        ValiderDateDebut();
        ValiderDateFin();
        ValiderNoteFinale();
        ValiderAppreciation();

        if (EleveErreur is not null || EnseignantErreur is not null || NomEntrepriseErreur is not null ||
            AdresseEntrepriseErreur is not null || ThemeStageErreur is not null || NomMaitreStageErreur is not null ||
            TelephoneMaitreStageErreur is not null || EmailMaitreStageErreur is not null ||
            DateDebutErreur is not null || DateFinErreur is not null || NoteFinaleErreur is not null ||
            AppreciationErreur is not null)
        {
            MessageErreur = "Corrigez les champs en rouge avant d'enregistrer.";
            return;
        }

        // Accepte la virgule (saisie naturelle en français, CurrentCulture)
        // ET le point (InvariantCulture) : un champ numérique ne doit pas
        // dépendre en silence de la culture du poste pour rester utilisable.
        decimal? noteFinale = null;
        if (!string.IsNullOrWhiteSpace(NoteFinale) &&
            (decimal.TryParse(NoteFinale, NumberStyles.Number, CultureInfo.CurrentCulture, out var valeurNote) ||
             decimal.TryParse(NoteFinale, NumberStyles.Number, CultureInfo.InvariantCulture, out valeurNote)))
        {
            noteFinale = valeurNote;
        }

        var nomContexte = EleveNomAffiche ?? NomEntreprise ?? "ce stage";
        EstEnCours = true;
        try
        {
            var ct = CancellationToken.None;

            if (EstCreation)
            {
                if (!_classeParEleve.TryGetValue(EleveSelectionne!.Id, out var info))
                {
                    MessageErreur = "Cet élève n'a plus d'inscription dans une classe professionnelle.";
                    return;
                }

                await _serviceStages.CreerStageAsync(new CreerStageApiRequest(
                    EleveSelectionne.Id, info.ClasseId, info.AnneeScolaireId, NomEntreprise!, AdresseEntreprise, ThemeStage!,
                    EnseignantTuteurSelectionne!.Id, NomMaitreStage!, TelephoneMaitreStage, EmailMaitreStage,
                    DateDebut!.Value.UtcDateTime, DateFin!.Value.UtcDateTime), ct);
            }
            else
            {
                await _serviceStages.ModifierStageAsync(_stageAModifier!.Id, new ModifierStageApiRequest(
                    NomEntreprise!, AdresseEntreprise, ThemeStage!, EnseignantTuteurSelectionne!.Id,
                    NomMaitreStage!, TelephoneMaitreStage, EmailMaitreStage,
                    DateDebut!.Value.UtcDateTime, DateFin!.Value.UtcDateTime, noteFinale, Appreciation), ct);
            }

            Fermer(true);
        }
        catch (Exception ex) when (ex is AppelApiEchoueException or GenieSoft.Domain.Exceptions.DomainException)
        {
            // DomainException couvre notamment le refus de GardeDroits (stage.creer/stage.modifier) —
            // balayage du 2026-10-24 après le même bug constaté sur ModifierEleveViewModel.
            MessageErreur = $"Impossible d'enregistrer le stage de {nomContexte} : {ex.Message}";
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            MessageErreur = $"Impossible d'enregistrer le stage de {nomContexte} : {TraducteurErreurs.VersMessageHumain(ex)}";
        }
        finally
        {
            EstEnCours = false;
        }
    }

    [RelayCommand]
    private void Annuler() => Fermer(false);
}
