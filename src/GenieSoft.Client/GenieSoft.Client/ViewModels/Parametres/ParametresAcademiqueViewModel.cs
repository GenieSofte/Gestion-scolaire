using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>
/// Onglet « Académique » de Paramètres (parametres.html:156-282), extrait de
/// ParametresViewModel (découpage du 2026-09-28) : année scolaire,
/// trimestres, paramètres académiques (seuil de passage, etc.), niveaux
/// scolaires, types d'évaluation, filières professionnelles. Contenu
/// déplacé tel quel — aucun comportement changé, voir RAPPORT.md pour
/// l'historique de conception.
/// </summary>
public partial class ParametresAcademiqueViewModel : ViewModelBase
{
    private readonly IEtablissementRepository _serviceEtablissement;
    private readonly IAnneeScolaireRepository _serviceAnneesScolaires;
    private readonly IPeriodeNotationRepository _servicePeriodesNotation;
    private readonly INiveauClasseRepository _serviceNiveauxClasses;
    private readonly ITypeEvaluationRepository _serviceTypesEvaluation;
    private readonly ITypeFiliereRepository _serviceTypesFilieres;
    private readonly IFiliereRepository _serviceFilieres;
    private readonly IStatutEleveRepository _serviceStatutsEleves;
    private readonly IStatutEnseignantRepository _serviceStatutsEnseignants;

    public ParametresAcademiqueViewModel(
        IEtablissementRepository serviceEtablissement, IAnneeScolaireRepository serviceAnneesScolaires,
        IPeriodeNotationRepository servicePeriodesNotation, INiveauClasseRepository serviceNiveauxClasses,
        ITypeEvaluationRepository serviceTypesEvaluation, ITypeFiliereRepository serviceTypesFilieres,
        IFiliereRepository serviceFilieres, IStatutEleveRepository serviceStatutsEleves,
        IStatutEnseignantRepository serviceStatutsEnseignants)
    {
        _serviceEtablissement = serviceEtablissement;
        _serviceAnneesScolaires = serviceAnneesScolaires;
        _servicePeriodesNotation = servicePeriodesNotation;
        _serviceNiveauxClasses = serviceNiveauxClasses;
        _serviceTypesEvaluation = serviceTypesEvaluation;
        _serviceTypesFilieres = serviceTypesFilieres;
        _serviceFilieres = serviceFilieres;
        _serviceStatutsEleves = serviceStatutsEleves;
        _serviceStatutsEnseignants = serviceStatutsEnseignants;

        _ = ChargerParametresAcademiquesEtablissementAsync();
        _ = ChargerFilieresAsync();
        _ = ChargerAnneesScolairesAsync();
        _ = ChargerNiveauxClassesAsync();
        _ = ChargerTypesEvaluationAsync();
        _ = ChargerStatutsElevesAsync();
        _ = ChargerStatutsEnseignantsAsync();
    }

    // ---------- 1. Année scolaire — réel (2026-09-21) ----------
    //
    // Le backend ne permet QUE de créer une année scolaire ou une période de
    // notation (aucun endpoint de modification/suppression n'existe,
    // vérifié) : plutôt que de faire semblant d'éditer les dates de l'année
    // "courante", cette carte liste les années déjà créées et propose d'en
    // créer une nouvelle — honnête vis-à-vis de ce que le serveur sait
    // vraiment faire.

    public ObservableCollection<AnneeScolaireApiDto> AnneesScolaires { get; } = [];

    [ObservableProperty]
    public partial AnneeScolaireApiDto? AnneeScolaireSelectionnee { get; set; }

    [ObservableProperty]
    public partial string NouvelleAnneeLibelle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial DateTimeOffset? NouvelleAnneeDebut { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? NouvelleAnneeFin { get; set; }

    [ObservableProperty]
    public partial string? ErreurAnneeScolaire { get; set; }

    [ObservableProperty]
    public partial bool EstEnCoursAjoutAnneeScolaire { get; set; }

    partial void OnAnneeScolaireSelectionneeChanged(AnneeScolaireApiDto? value) => _ = ChargerPeriodesNotationAsync();

    private async Task ChargerAnneesScolairesAsync()
    {
        try
        {
            var annees = await _serviceAnneesScolaires.ObtenirAnneesScolairesAsync(CancellationToken.None);
            AnneesScolaires.Clear();
            foreach (var annee in annees.OrderByDescending(a => a.DateDebut)) AnneesScolaires.Add(annee);
            AnneeScolaireSelectionnee = AnneesScolaires.FirstOrDefault();
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurAnneeScolaire = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurAnneeScolaire = TraducteurErreurs.VersMessageHumain(ex);
        }
    }

    [RelayCommand]
    private async Task AjouterAnneeScolaireAsync()
    {
        ErreurAnneeScolaire = string.IsNullOrWhiteSpace(NouvelleAnneeLibelle) ? "Le libellé est obligatoire (ex. « 2027-2028 »)."
            : NouvelleAnneeDebut is null || NouvelleAnneeFin is null ? "Les deux dates sont obligatoires."
            : NouvelleAnneeFin <= NouvelleAnneeDebut ? "La date de fin doit être postérieure à la date de début."
            : null;
        if (ErreurAnneeScolaire is not null) return;

        EstEnCoursAjoutAnneeScolaire = true;
        try
        {
            var libelle = NouvelleAnneeLibelle.Trim();
            var debut = NouvelleAnneeDebut!.Value.UtcDateTime;
            var fin = NouvelleAnneeFin!.Value.UtcDateTime;
            var id = await _serviceAnneesScolaires.CreerAnneeScolaireAsync(new CreerAnneeScolaireApiRequest(libelle, debut, fin), CancellationToken.None);

            var nouvelle = new AnneeScolaireApiDto(id, libelle, debut, fin);
            AnneesScolaires.Insert(0, nouvelle);
            AnneeScolaireSelectionnee = nouvelle;
            NouvelleAnneeLibelle = string.Empty;
            NouvelleAnneeDebut = null;
            NouvelleAnneeFin = null;
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurAnneeScolaire = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurAnneeScolaire = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursAjoutAnneeScolaire = false;
        }
    }

    /// <summary>"Modifier" (menu "…" de chaque année scolaire) : ouvre la modale
    /// et remplace la ligne en mémoire si elle a été enregistrée.</summary>
    [RelayCommand]
    private async Task ModifierAnneeScolaireAsync(AnneeScolaireApiDto annee)
    {
        var vm = new ModifierAnneeScolaireViewModel(annee, _serviceAnneesScolaires);
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        if (enregistre == true)
        {
            await ChargerAnneesScolairesAsync();
        }
    }

    /// <summary>"Archiver" (menu "…" de chaque année scolaire) : supprime
    /// logiquement l'année (DELETE /api/annees-scolaires/{id}), avec confirmation.</summary>
    [RelayCommand]
    private async Task ArchiverAnneeScolaireAsync(AnneeScolaireApiDto annee)
    {
        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            "Archiver cette année scolaire ?",
            $"{annee.Libelle} sera archivée et ne sera plus visible dans la liste.",
            ct => _serviceAnneesScolaires.ArchiverAnneeScolaireAsync(annee.Id, ct),
            texteConfirmer: "Archiver",
            destructif: true);

        if (confirme)
        {
            await ChargerAnneesScolairesAsync();
        }
    }

    // ---------- Trimestres (périodes de notation) — réel (2026-09-21) ----------
    //
    // Même constat que l'année scolaire : créer une période fonctionne
    // (POST /api/periodes-notation), la modifier/la retirer n'existe pas.
    // Les périodes déjà créées s'affichent donc en lecture seule, seul
    // l'ajout est un vrai formulaire. Le contrôle de chevauchement reste une
    // aide cliente (le serveur ne le vérifie pas) : mieux vaut prévenir
    // l'utilisateur avant l'envoi qu'échouer silencieusement après.

    public ObservableCollection<PeriodeNotationApiDto> PeriodesNotation { get; } = [];

    [ObservableProperty]
    public partial string NouveauTrimestreNom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial DateTimeOffset? NouveauTrimestreDebut { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? NouveauTrimestreFin { get; set; }

    [ObservableProperty]
    public partial string? ErreurTrimestre { get; set; }

    [ObservableProperty]
    public partial bool EstEnCoursAjoutTrimestre { get; set; }

    private async Task ChargerPeriodesNotationAsync()
    {
        PeriodesNotation.Clear();
        if (AnneeScolaireSelectionnee is null) return;

        try
        {
            var periodes = await _servicePeriodesNotation.ObtenirPeriodesNotationAsync(CancellationToken.None);
            foreach (var periode in periodes.Where(p => p.AnneeScolaireId == AnneeScolaireSelectionnee.Id).OrderBy(p => p.DateDebut))
                PeriodesNotation.Add(periode);
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurTrimestre = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurTrimestre = TraducteurErreurs.VersMessageHumain(ex);
        }
    }

    [RelayCommand]
    private async Task AjouterTrimestreAsync()
    {
        if (AnneeScolaireSelectionnee is null)
        {
            ErreurTrimestre = "Créez d'abord une année scolaire.";
            return;
        }

        ErreurTrimestre = string.IsNullOrWhiteSpace(NouveauTrimestreNom) ? "Le nom est obligatoire (ex. « Trimestre 1 »)."
            : NouveauTrimestreDebut is null || NouveauTrimestreFin is null ? "Les deux dates sont obligatoires."
            : NouveauTrimestreFin <= NouveauTrimestreDebut ? "La date de fin doit être postérieure à la date de début."
            : PeriodesNotation.Any(p => NouveauTrimestreDebut!.Value.UtcDateTime <= p.DateFin && p.DateDebut <= NouveauTrimestreFin!.Value.UtcDateTime)
                ? "Cette période chevauche un trimestre déjà créé pour cette année scolaire."
            : null;
        if (ErreurTrimestre is not null) return;

        EstEnCoursAjoutTrimestre = true;
        try
        {
            var nom = NouveauTrimestreNom.Trim();
            var debut = NouveauTrimestreDebut!.Value.UtcDateTime;
            var fin = NouveauTrimestreFin!.Value.UtcDateTime;
            var id = await _servicePeriodesNotation.CreerPeriodeNotationAsync(
                new CreerPeriodeNotationApiRequest(AnneeScolaireSelectionnee.Id, nom, debut, fin), CancellationToken.None);

            PeriodesNotation.Add(new PeriodeNotationApiDto(id, AnneeScolaireSelectionnee.Id, nom, debut, fin, Cloturee: false, EnCours: false));
            NouveauTrimestreNom = string.Empty;
            NouveauTrimestreDebut = null;
            NouveauTrimestreFin = null;
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurTrimestre = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurTrimestre = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursAjoutTrimestre = false;
        }
    }

    /// <summary>"Modifier" (menu "…" de chaque trimestre) : ouvre la modale
    /// et recharge la liste si elle a été enregistrée.</summary>
    [RelayCommand]
    private async Task ModifierTrimestreAsync(PeriodeNotationApiDto periode)
    {
        var vm = new ModifierPeriodeNotationViewModel(periode, _servicePeriodesNotation);
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        if (enregistre == true)
        {
            await ChargerPeriodesNotationAsync();
        }
    }

    /// <summary>"Archiver" (menu "…" de chaque trimestre) : supprime
    /// logiquement la période (DELETE /api/periodes-notation/{id}), avec confirmation.</summary>
    [RelayCommand]
    private async Task ArchiverTrimestreAsync(PeriodeNotationApiDto periode)
    {
        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            "Archiver ce trimestre ?",
            $"{periode.Nom} sera archivé et ne sera plus visible dans la liste.",
            ct => _servicePeriodesNotation.ArchiverPeriodeNotationAsync(periode.Id, ct),
            texteConfirmer: "Archiver",
            destructif: true);

        if (confirme)
        {
            await ChargerPeriodesNotationAsync();
        }
    }

    // ---------- 2. Paramètres académiques — réel (2026-09-21) ----------
    //
    // Regroupés sur Etablissement (nouveaux champs, un seul PUT) plutôt qu'en
    // 5 réglages épars : ce sont conceptuellement les mêmes "paramètres
    // d'établissement" que l'identité juste au-dessus, seulement enregistrés
    // séparément (formulaire distinct, pas de bouton "Enregistrer" commun).

    [ObservableProperty]
    public partial decimal SeuilMoyennePassage { get; set; } = 10m;

    [ObservableProperty]
    public partial int DelaiJustificationAbsenceJours { get; set; } = 5;

    [ObservableProperty]
    public partial int CapaciteMaxClasse { get; set; } = 60;

    [ObservableProperty]
    public partial bool BlocageBulletinImpaye { get; set; } = true;

    [ObservableProperty]
    public partial bool MatriculeAutomatique { get; set; } = true;

    [ObservableProperty]
    public partial bool EstEnCoursEnregistrementParametresAcademiques { get; set; }

    [ObservableProperty]
    public partial string? MessageParametresAcademiques { get; set; }

    /// <summary>Charge les 5 champs académiques de l'établissement (GET
    /// /api/etablissement) au démarrage — même endpoint que
    /// <see cref="ParametresGeneralViewModel"/>, deux consommateurs
    /// distincts (identité vs paramètres académiques), acceptable pour la
    /// clarté de la séparation depuis le découpage du 2026-09-28.</summary>
    private async Task ChargerParametresAcademiquesEtablissementAsync()
    {
        try
        {
            var etablissement = await _serviceEtablissement.ObtenirEtablissementAsync(CancellationToken.None);
            SeuilMoyennePassage = etablissement.SeuilMoyennePassage;
            DelaiJustificationAbsenceJours = etablissement.DelaiJustificationAbsenceJours;
            CapaciteMaxClasse = etablissement.CapaciteMaxClasse;
            BlocageBulletinImpaye = etablissement.BlocageBulletinSiImpaye;
            MatriculeAutomatique = etablissement.GenerationMatriculeAutomatique;
        }
        catch (AppelApiEchoueException ex)
        {
            MessageParametresAcademiques = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            MessageParametresAcademiques = TraducteurErreurs.VersMessageHumain(ex);
        }
    }

    [RelayCommand]
    private void DefinirMatriculeAutomatique() => MatriculeAutomatique = true;

    [RelayCommand]
    private void DefinirMatriculeManuel() => MatriculeAutomatique = false;

    [RelayCommand]
    private async Task EnregistrerParametresAcademiquesAsync()
    {
        EstEnCoursEnregistrementParametresAcademiques = true;
        MessageParametresAcademiques = null;
        try
        {
            await _serviceEtablissement.ModifierParametresAcademiquesAsync(
                new ModifierParametresAcademiquesEtablissementApiRequest(
                    SeuilMoyennePassage, DelaiJustificationAbsenceJours, CapaciteMaxClasse, BlocageBulletinImpaye, MatriculeAutomatique),
                CancellationToken.None);
            MessageParametresAcademiques = "Paramètres enregistrés.";
        }
        catch (AppelApiEchoueException ex)
        {
            MessageParametresAcademiques = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            MessageParametresAcademiques = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursEnregistrementParametresAcademiques = false;
        }
    }

    // ---------- 3. Niveaux scolaires — réel (2026-09-21) ----------
    //
    // Remplace les 13 cases à cocher d'un référentiel figé (jamais relié à
    // rien côté serveur) par la vraie ressource NiveauClasse (GET/POST
    // /api/niveaux-classes, déjà là mais jamais consommée) : liste réelle
    // groupée par cycle + formulaire d'ajout, même patron que Filières
    // professionnelles juste en dessous.

    public ObservableCollection<NiveauClasseApiDto> NiveauxClasses { get; } = [];

    public IReadOnlyList<NiveauClasseApiDto> NiveauxPrimaire => NiveauxClasses.Where(n => n.Cycle == CycleApi.Primaire).ToList();
    public IReadOnlyList<NiveauClasseApiDto> NiveauxCollege => NiveauxClasses.Where(n => n.Cycle == CycleApi.College).ToList();
    public IReadOnlyList<NiveauClasseApiDto> NiveauxLycee => NiveauxClasses.Where(n => n.Cycle == CycleApi.Lycee).ToList();

    [ObservableProperty]
    public partial string NouveauNiveauNom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial CycleApi NouveauNiveauCycle { get; set; } = CycleApi.College;

    [ObservableProperty]
    public partial string? ErreurNiveauClasse { get; set; }

    [ObservableProperty]
    public partial bool EstEnCoursAjoutNiveauClasse { get; set; }

    [RelayCommand]
    private void DefinirNouveauNiveauCyclePrimaire() => NouveauNiveauCycle = CycleApi.Primaire;

    [RelayCommand]
    private void DefinirNouveauNiveauCycleCollege() => NouveauNiveauCycle = CycleApi.College;

    [RelayCommand]
    private void DefinirNouveauNiveauCycleLycee() => NouveauNiveauCycle = CycleApi.Lycee;

    private async Task ChargerNiveauxClassesAsync()
    {
        try
        {
            var niveaux = await _serviceNiveauxClasses.ObtenirNiveauxClassesAsync(CancellationToken.None);
            NiveauxClasses.Clear();
            foreach (var niveau in niveaux) NiveauxClasses.Add(niveau);
            NotifierNiveauxParCycle();
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurNiveauClasse = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurNiveauClasse = TraducteurErreurs.VersMessageHumain(ex);
        }
    }

    private void NotifierNiveauxParCycle()
    {
        OnPropertyChanged(nameof(NiveauxPrimaire));
        OnPropertyChanged(nameof(NiveauxCollege));
        OnPropertyChanged(nameof(NiveauxLycee));
    }

    [RelayCommand]
    private async Task AjouterNiveauClasseAsync()
    {
        ErreurNiveauClasse = string.IsNullOrWhiteSpace(NouveauNiveauNom) ? "Le nom est obligatoire (ex. « 6ème »)." : null;
        if (ErreurNiveauClasse is not null) return;

        EstEnCoursAjoutNiveauClasse = true;
        try
        {
            var nom = NouveauNiveauNom.Trim();
            var id = await _serviceNiveauxClasses.CreerNiveauClasseAsync(new CreerNiveauClasseApiRequest(nom, NouveauNiveauCycle), CancellationToken.None);
            NiveauxClasses.Add(new NiveauClasseApiDto(id, nom, NouveauNiveauCycle));
            NotifierNiveauxParCycle();
            NouveauNiveauNom = string.Empty;
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurNiveauClasse = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurNiveauClasse = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursAjoutNiveauClasse = false;
        }
    }

    /// <summary>"Modifier" (menu "…" de chaque niveau) : ouvre la modale de
    /// renommage et recharge la liste si elle a été enregistrée.</summary>
    [RelayCommand]
    private async Task ModifierNiveauClasseAsync(NiveauClasseApiDto niveau)
    {
        var vm = new ModifierNiveauClasseViewModel(niveau, _serviceNiveauxClasses);
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        if (enregistre == true)
        {
            await ChargerNiveauxClassesAsync();
        }
    }

    /// <summary>"Archiver" (menu "…" de chaque niveau) : supprime
    /// logiquement le niveau (DELETE /api/niveaux-classes/{id}), avec confirmation.</summary>
    [RelayCommand]
    private async Task ArchiverNiveauClasseAsync(NiveauClasseApiDto niveau)
    {
        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            "Archiver ce niveau ?",
            $"{niveau.Nom} sera archivé et ne sera plus visible dans la liste.",
            ct => _serviceNiveauxClasses.ArchiverNiveauClasseAsync(niveau.Id, ct),
            texteConfirmer: "Archiver",
            destructif: true);

        if (confirme)
        {
            await ChargerNiveauxClassesAsync();
        }
    }

    // ---------- 4. Types d'évaluation — réel (2026-09-21) ----------
    //
    // Brancher sur l'API existante (GET/POST /api/types-evaluation, jamais
    // appelée jusqu'ici malgré son existence) : les 6 types "Systeme" sont
    // désormais ceux réellement seedés côté serveur, plus ceux ajoutés par
    // l'établissement. Aucune suppression : pas d'endpoint DELETE, donc pas
    // de bouton retirer (contrairement à la maquette d'origine).

    public ObservableCollection<TypeEvaluationApiDto> TypesEvaluation { get; } = [];

    [ObservableProperty]
    public partial string NouveauTypeEvaluationCode { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NouveauTypeEvaluationLibelle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? ErreurTypeEvaluation { get; set; }

    [ObservableProperty]
    public partial bool EstEnCoursAjoutTypeEvaluation { get; set; }

    private async Task ChargerTypesEvaluationAsync()
    {
        try
        {
            var types = await _serviceTypesEvaluation.ObtenirTypesEvaluationAsync(CancellationToken.None);
            TypesEvaluation.Clear();
            foreach (var type in types) TypesEvaluation.Add(type);
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurTypeEvaluation = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurTypeEvaluation = TraducteurErreurs.VersMessageHumain(ex);
        }
    }

    [RelayCommand]
    private async Task AjouterTypeEvaluationAsync()
    {
        ErreurTypeEvaluation = string.IsNullOrWhiteSpace(NouveauTypeEvaluationCode) ? "Le code est obligatoire (ex. « TP »)."
            : string.IsNullOrWhiteSpace(NouveauTypeEvaluationLibelle) ? "Le libellé est obligatoire (ex. « Travaux pratiques »)."
            : null;
        if (ErreurTypeEvaluation is not null) return;

        EstEnCoursAjoutTypeEvaluation = true;
        try
        {
            var code = NouveauTypeEvaluationCode.Trim();
            var libelle = NouveauTypeEvaluationLibelle.Trim();
            var id = await _serviceTypesEvaluation.CreerTypeEvaluationAsync(new CreerTypeEvaluationApiRequest(code, libelle), CancellationToken.None);
            TypesEvaluation.Add(new TypeEvaluationApiDto(id, code, libelle, Systeme: false));
            NouveauTypeEvaluationCode = string.Empty;
            NouveauTypeEvaluationLibelle = string.Empty;
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurTypeEvaluation = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurTypeEvaluation = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursAjoutTypeEvaluation = false;
        }
    }

    /// <summary>"Modifier" (menu "…" de chaque type propre à l'établissement —
    /// jamais un type système, voir TypeEvaluationApiDto.Systeme) : ouvre la
    /// modale et recharge la liste si elle a été enregistrée.</summary>
    [RelayCommand]
    private async Task ModifierTypeEvaluationAsync(TypeEvaluationApiDto type)
    {
        var vm = new ModifierTypeEvaluationViewModel(type, _serviceTypesEvaluation);
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        if (enregistre == true)
        {
            await ChargerTypesEvaluationAsync();
        }
    }

    /// <summary>"Archiver" (menu "…" de chaque type propre à l'établissement) :
    /// supprime logiquement le type (DELETE /api/types-evaluation/{id}), avec confirmation.</summary>
    [RelayCommand]
    private async Task ArchiverTypeEvaluationAsync(TypeEvaluationApiDto type)
    {
        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            "Archiver ce type d'évaluation ?",
            $"{type.Libelle} sera archivé et ne sera plus visible dans la liste.",
            ct => _serviceTypesEvaluation.ArchiverTypeEvaluationAsync(type.Id, ct),
            texteConfirmer: "Archiver",
            destructif: true);

        if (confirme)
        {
            await ChargerTypesEvaluationAsync();
        }
    }

    // ---------- 5. Filières professionnelles ----------
    //
    // Visible seulement si TypeProfessionnelActif (ParametresGeneralViewModel) :
    // les filières (CAP, BEP, BTS…) et leurs types se créent librement par
    // établissement, la liste exacte n'étant standardisée nulle part (Étude
    // des besoins, partie 11).

    public ObservableCollection<TypeFiliereApiDto> TypesFilieres { get; } = [];

    public ObservableCollection<FiliereApiDto> Filieres { get; } = [];

    [ObservableProperty]
    public partial TypeFiliereApiDto? TypeFiliereSelectionne { get; set; }

    [ObservableProperty]
    public partial string NouvelleFiliereNom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? ErreurFiliere { get; set; }

    [ObservableProperty]
    public partial bool EstEnCoursAjoutFiliere { get; set; }

    [ObservableProperty]
    public partial string NouveauTypeFiliereCode { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NouveauTypeFiliereNom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? ErreurTypeFiliere { get; set; }

    [ObservableProperty]
    public partial bool EstEnCoursAjoutTypeFiliere { get; set; }

    private async Task ChargerFilieresAsync()
    {
        try
        {
            var types = await _serviceTypesFilieres.ObtenirTypesFilieresAsync(CancellationToken.None);
            TypesFilieres.Clear();
            foreach (var type in types) TypesFilieres.Add(type);
            TypeFiliereSelectionne = TypesFilieres.FirstOrDefault();

            var filieres = await _serviceFilieres.ObtenirFilieresAsync(CancellationToken.None);
            Filieres.Clear();
            foreach (var filiere in filieres) Filieres.Add(filiere);
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurFiliere = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurFiliere = TraducteurErreurs.VersMessageHumain(ex);
        }
    }

    [RelayCommand]
    private async Task AjouterTypeFiliereAsync()
    {
        if (string.IsNullOrWhiteSpace(NouveauTypeFiliereCode) || string.IsNullOrWhiteSpace(NouveauTypeFiliereNom))
        {
            ErreurTypeFiliere = "Entrez un code et un nom avant d'ajouter.";
            return;
        }

        ErreurTypeFiliere = null;
        EstEnCoursAjoutTypeFiliere = true;
        try
        {
            var code = NouveauTypeFiliereCode.Trim();
            var nom = NouveauTypeFiliereNom.Trim();
            var id = await _serviceTypesFilieres.CreerTypeFiliereAsync(new CreerTypeFiliereApiRequest(code, nom), CancellationToken.None);

            var nouveau = new TypeFiliereApiDto(id, code, nom, Systeme: false);
            TypesFilieres.Add(nouveau);
            TypeFiliereSelectionne = nouveau;
            NouveauTypeFiliereCode = string.Empty;
            NouveauTypeFiliereNom = string.Empty;
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurTypeFiliere = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurTypeFiliere = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursAjoutTypeFiliere = false;
        }
    }

    [RelayCommand]
    private async Task AjouterFiliereAsync()
    {
        ErreurFiliere = TypeFiliereSelectionne is null ? "Ajoutez d'abord un type de filière."
            : string.IsNullOrWhiteSpace(NouvelleFiliereNom) ? "Entrez un nom avant d'ajouter."
            : null;
        if (ErreurFiliere is not null) return;

        EstEnCoursAjoutFiliere = true;
        try
        {
            var nom = NouvelleFiliereNom.Trim();
            var id = await _serviceFilieres.CreerFiliereAsync(new CreerFiliereApiRequest(nom, TypeFiliereSelectionne!.Id), CancellationToken.None);
            Filieres.Add(new FiliereApiDto(id, nom, TypeFiliereSelectionne.Id));
            NouvelleFiliereNom = string.Empty;
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurFiliere = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurFiliere = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursAjoutFiliere = false;
        }
    }

    /// <summary>"Modifier" (menu "…" de chaque filière) : ouvre la modale de
    /// renommage et recharge la liste si elle a été enregistrée.</summary>
    [RelayCommand]
    private async Task ModifierFiliereAsync(FiliereApiDto filiere)
    {
        var vm = new ModifierFiliereViewModel(filiere, _serviceFilieres);
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        if (enregistre == true)
        {
            await ChargerFilieresAsync();
        }
    }

    /// <summary>"Archiver" (menu "…" de chaque filière) : supprime
    /// logiquement la filière (DELETE /api/filieres/{id}), avec confirmation.</summary>
    [RelayCommand]
    private async Task ArchiverFiliereAsync(FiliereApiDto filiere)
    {
        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            "Archiver cette filière ?",
            $"{filiere.Nom} sera archivée et ne sera plus visible dans la liste.",
            ct => _serviceFilieres.ArchiverFiliereAsync(filiere.Id, ct),
            texteConfirmer: "Archiver",
            destructif: true);

        if (confirme)
        {
            await ChargerFilieresAsync();
        }
    }

    // ---------- 6. Statuts des élèves (2026-10-02, RAPPORT.md §39.19) ----------
    //
    // Nouvel écran — jusqu'ici, AUCUNE UI ne permettait de créer un statut
    // d'élève (seul GET/POST /api/statuts-eleves existait, jamais appelé
    // par le client). Conséquence directe d'un bug réel signalé par
    // l'utilisateur : "Archiver"/"Réactiver" (ElevesListeViewModel) et
    // "Désactiver" (ElevesFicheViewModel) cherchent un statut adapté, mais
    // un établissement qui n'en a jamais créé un ne peut tout simplement
    // pas en faire apparaître. Même constat que Types d'évaluation
    // ci-dessus : aucun endpoint de modification/suppression n'existe pour
    // cette ressource (vérifié, StatutsElevesController) — liste en
    // lecture seule, seul l'ajout est un vrai formulaire.
    //
    // Code dérivé automatiquement du libellé (majuscules, accents retirés,
    // espaces -> "_") plutôt que demandé séparément : un établissement n'a
    // aucune raison de connaître la notion de "code" distincte du libellé
    // qu'il tape, et c'est justement une divergence de code qui a causé le
    // bug ci-dessus — mieux vaut ne jamais exposer ce champ à la saisie
    // libre.

    public ObservableCollection<StatutEleveApiDto> StatutsEleves { get; } = [];

    [ObservableProperty]
    public partial string NouveauStatutLibelle { get; set; } = string.Empty;

    /// <summary>Décoché par défaut : le cas d'usage le plus probable de cet
    /// écran est justement de créer le statut "sortant" qui manque pour
    /// qu'Archiver fonctionne (voir le commentaire de tête) — un statut qui
    /// compte comme actif ("Admis", "Redoublant"...) est le cas moins
    /// fréquent.</summary>
    [ObservableProperty]
    public partial bool NouveauStatutCompteCommeActif { get; set; }

    [ObservableProperty]
    public partial string? ErreurStatutEleve { get; set; }

    [ObservableProperty]
    public partial bool EstEnCoursAjoutStatutEleve { get; set; }

    private async Task ChargerStatutsElevesAsync()
    {
        try
        {
            var statuts = await _serviceStatutsEleves.ObtenirStatutsElevesAsync(CancellationToken.None);
            StatutsEleves.Clear();
            foreach (var statut in statuts) StatutsEleves.Add(statut);
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurStatutEleve = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurStatutEleve = TraducteurErreurs.VersMessageHumain(ex);
        }
    }

    [RelayCommand]
    private async Task AjouterStatutEleveAsync()
    {
        var libelle = NouveauStatutLibelle.Trim();
        var code = GenererCodeDepuisLibelle(libelle);
        ErreurStatutEleve = string.IsNullOrWhiteSpace(libelle) ? "Le libellé est obligatoire (ex. « Transféré »)."
            : libelle.Length > 100 ? "Le libellé ne doit pas dépasser 100 caractères."
            : code.Length == 0 ? "Ce libellé doit contenir au moins une lettre ou un chiffre."
            : StatutsEleves.Any(s => s.Code == code) ? "Un statut équivalent existe déjà."
            : null;
        if (ErreurStatutEleve is not null) return;

        EstEnCoursAjoutStatutEleve = true;
        try
        {
            var compteCommeActif = NouveauStatutCompteCommeActif;
            var id = await _serviceStatutsEleves.CreerStatutEleveAsync(
                new CreerStatutEleveApiRequest(code, libelle, compteCommeActif), CancellationToken.None);

            StatutsEleves.Add(new StatutEleveApiDto(id, code, libelle, Systeme: false, compteCommeActif));
            NouveauStatutLibelle = string.Empty;
            NouveauStatutCompteCommeActif = false;
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurStatutEleve = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurStatutEleve = TraducteurErreurs.VersMessageHumain(ex);
        }
        catch (DbUpdateException)
        {
            ErreurStatutEleve = "Un statut équivalent existe déjà.";
        }
        finally
        {
            EstEnCoursAjoutStatutEleve = false;
        }
    }

    /// <summary>Majuscules, accents retirés, tout caractère non alphanumérique
    /// remplacé par "_" (sans doublon ni "_" en bout), borné à 50 caractères
    /// (même borne que StatutEleve.Code côté Domaine).</summary>
    private static string GenererCodeDepuisLibelle(string libelle)
    {
        var normalise = libelle.ToUpperInvariant().Normalize(NormalizationForm.FormD);
        var sansAccents = new string(normalise.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());

        var builder = new StringBuilder();
        var dernierEstUnderscore = false;
        foreach (var c in sansAccents)
        {
            if (char.IsLetterOrDigit(c))
            {
                builder.Append(c);
                dernierEstUnderscore = false;
            }
            else if (!dernierEstUnderscore && builder.Length > 0)
            {
                builder.Append('_');
                dernierEstUnderscore = true;
            }
        }

        var code = builder.ToString().TrimEnd('_');
        return code.Length > 50 ? code[..50] : code;
    }

    // ---------- 7. Statuts des enseignants — réel (2026-10-04) ----------
    //
    // Même raisonnement que la section 6 (Statuts des élèves) :
    // StatutsEnseignantsController n'expose que GET et POST, donc cette
    // carte est lecture seule + ajout uniquement. Pas de CompteCommeActif
    // ici : contrairement à StatutEleve, StatutEnseignant ne porte que
    // Code/Libelle/Systeme — Actif/Inactif d'un enseignant est un champ
    // séparé (Enseignant.Actif, basculé par "Désactiver/Réactiver" dans la
    // liste), jamais dérivé du statut d'emploi (Vacataire/Permanent/etc.).
    // Code dérivé automatiquement du libellé, même helper que les statuts
    // d'élève (GenererCodeDepuisLibelle ci-dessus).

    public ObservableCollection<StatutEnseignantApiDto> StatutsEnseignants { get; } = [];

    [ObservableProperty]
    public partial string NouveauStatutEnseignantLibelle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? ErreurStatutEnseignant { get; set; }

    [ObservableProperty]
    public partial bool EstEnCoursAjoutStatutEnseignant { get; set; }

    private async Task ChargerStatutsEnseignantsAsync()
    {
        try
        {
            var statuts = await _serviceStatutsEnseignants.ObtenirStatutsEnseignantsAsync(CancellationToken.None);
            StatutsEnseignants.Clear();
            foreach (var statut in statuts) StatutsEnseignants.Add(statut);
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurStatutEnseignant = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurStatutEnseignant = TraducteurErreurs.VersMessageHumain(ex);
        }
    }

    [RelayCommand]
    private async Task AjouterStatutEnseignantAsync()
    {
        var libelle = NouveauStatutEnseignantLibelle.Trim();
        var code = GenererCodeDepuisLibelle(libelle);
        ErreurStatutEnseignant = string.IsNullOrWhiteSpace(libelle) ? "Le libellé est obligatoire (ex. « Vacataire »)."
            : libelle.Length > 100 ? "Le libellé ne doit pas dépasser 100 caractères."
            : code.Length == 0 ? "Ce libellé doit contenir au moins une lettre ou un chiffre."
            : StatutsEnseignants.Any(s => s.Code == code) ? "Un statut équivalent existe déjà."
            : null;
        if (ErreurStatutEnseignant is not null) return;

        EstEnCoursAjoutStatutEnseignant = true;
        try
        {
            var id = await _serviceStatutsEnseignants.CreerStatutEnseignantAsync(
                new CreerStatutEnseignantApiRequest(code, libelle), CancellationToken.None);

            StatutsEnseignants.Add(new StatutEnseignantApiDto(id, code, libelle, Systeme: false));
            NouveauStatutEnseignantLibelle = string.Empty;
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurStatutEnseignant = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurStatutEnseignant = TraducteurErreurs.VersMessageHumain(ex);
        }
        catch (DbUpdateException)
        {
            ErreurStatutEnseignant = "Un statut équivalent existe déjà.";
        }
        finally
        {
            EstEnCoursAjoutStatutEnseignant = false;
        }
    }
}
