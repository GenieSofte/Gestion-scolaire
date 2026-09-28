using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>
/// Alimente ParametresView (parametres.html, 802 lignes) : le plus dense
/// écran du prototype (5 onglets, ~12 sections), découpé en 4 lots
/// dispatchables H1-H4 (même logique que C1-C4/D1-D4/E1-E4). Cette classe ne
/// porte, pour l'instant (Phase H1), que le mécanisme de sélection d'onglet
/// et le contenu de l'onglet « Général » (identité de l'établissement,
/// parametres.html:96-153) — les propriétés H2-H4 (année scolaire,
/// trimestres, grilles tarifaires, sécurité, apparence) viendront s'ajouter
/// ici lot par lot, SANS jamais renommer <see cref="OngletActif"/> ni les
/// propriétés de cycles/secteur ci-dessous (interfaces documentées dans le
/// brief H1, lues par H2-H4 comme référence).
///
/// Palette de commandes, modale "Nouvelle grille tarifaire", upload réel du
/// logo, vrai changement de thème (Application.Current.RequestedThemeVariant)
/// et toute navigation réelle : HORS PÉRIMÈTRE de toute la Phase H, comme sur
/// tous les écrans précédents — décision du contrôleur, brief H1.
/// </summary>
public partial class ParametresViewModel : ViewModelBase, IDemandeNavigation
{
    // ---------- Navigation verticale des paramètres ----------
    //
    // Réorganisée le 2026-09-21 (recommandation UX/UI validée) : les 5
    // onglets se répartissent en 2 groupes visuellement séparés — les
    // réglages d'ÉTABLISSEMENT (Identité, Académique, Frais de scolarité,
    // partagés par tout le monde) et ceux de CE POSTE (Compte et sécurité,
    // Apparence, propres à cette machine/cet utilisateur). OngletCle
    // (string) remplace l'ancien index entier : chaque item de nav est
    // désormais un bouton (SelectionnerOngletCommand) plutôt qu'un
    // ListBoxItem, ce qui permet d'intercaler librement des en-têtes de
    // groupe sans décaler d'index. Les 5 propriétés OngletEst* ci-dessous
    // gardent leur nom (pilotent déjà l'IsVisible des 5 panneaux) pour ne
    // rien casser côté vue.

    [ObservableProperty]
    public partial string OngletCle { get; set; } = "general";

    public bool OngletEstGeneral => OngletCle == "general";
    public bool OngletEstAcademique => OngletCle == "academique";
    public bool OngletEstFrais => OngletCle == "frais";
    public bool OngletEstSecurite => OngletCle == "securite";
    public bool OngletEstApparence => OngletCle == "apparence";

    partial void OnOngletCleChanged(string value)
    {
        OnPropertyChanged(nameof(OngletEstGeneral));
        OnPropertyChanged(nameof(OngletEstAcademique));
        OnPropertyChanged(nameof(OngletEstFrais));
        OnPropertyChanged(nameof(OngletEstSecurite));
        OnPropertyChanged(nameof(OngletEstApparence));
    }

    [RelayCommand]
    private void SelectionnerOnglet(string cle) => OngletCle = cle;

    // ---------- Identité de l'établissement (parametres.html:96-153) ----------
    //
    // Logo (avatar-upload, :102-111), les 4 cases "Afficher le logo sur"
    // (:113-119) et le champ "Code établissement" désactivé (:126) sont
    // INERTES par décision explicite du brief (même traitement que la photo
    // élève de C4/ElevesNouveauView) : aucune propriété ici, littéraux
    // directement dans la vue. Tous les autres champs SONT liés, même sans
    // validation (aucun bouton de soumission sur cet écran, contrairement à
    // ElevesNouveauView) : conserver la valeur tapée par l'utilisateur d'une
    // interaction à l'autre est le comportement attendu d'un formulaire de
    // réglages, même patron que les champs sans erreur de C4 (ex.
    // EtablissementPrecedent).

    [ObservableProperty]
    public partial string NumeroAgrement { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NomEtablissement { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Ville { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Telephone { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Email { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Signataire { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string FonctionSignataire { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool EstEnCoursChargementIdentite { get; set; }

    [ObservableProperty]
    public partial bool EstEnCoursEnregistrementIdentite { get; set; }

    [ObservableProperty]
    public partial string? MessageIdentite { get; set; }

    /// <summary>Charge l'identité réelle de l'établissement (GET /api/etablissement) au démarrage.</summary>
    private async Task ChargerEtablissementAsync()
    {
        EstEnCoursChargementIdentite = true;
        try
        {
            var etablissement = await _serviceEtablissement.ObtenirEtablissementAsync(CancellationToken.None);
            NumeroAgrement = etablissement.NumeroAgrement ?? string.Empty;
            NomEtablissement = etablissement.Nom;
            Ville = etablissement.Ville ?? string.Empty;
            Telephone = etablissement.Telephone ?? string.Empty;
            Email = etablissement.Email ?? string.Empty;
            Signataire = etablissement.NomSignataire ?? string.Empty;
            FonctionSignataire = etablissement.FonctionSignataire ?? string.Empty;
            _logoUrlCharge = etablissement.LogoUrl;

            _secteur = etablissement.Secteur;
            OnPropertyChanged(nameof(SecteurEstPublic));
            OnPropertyChanged(nameof(SecteurLibelle));

            SeuilMoyennePassage = etablissement.SeuilMoyennePassage;
            DelaiJustificationAbsenceJours = etablissement.DelaiJustificationAbsenceJours;
            CapaciteMaxClasse = etablissement.CapaciteMaxClasse;
            BlocageBulletinImpaye = etablissement.BlocageBulletinSiImpaye;
            MatriculeAutomatique = etablissement.GenerationMatriculeAutomatique;
        }
        catch (AppelApiEchoueException ex)
        {
            MessageIdentite = ex.Message;
        }
        finally
        {
            EstEnCoursChargementIdentite = false;
        }
    }

    [RelayCommand]
    private async Task EnregistrerIdentiteAsync()
    {
        EstEnCoursEnregistrementIdentite = true;
        MessageIdentite = null;
        try
        {
            await _serviceEtablissement.ModifierIdentiteAsync(
                new ModifierIdentiteEtablissementApiRequest(
                    NomEtablissement, Ville, null, Telephone, Email, _logoUrlCharge, Signataire, FonctionSignataire, NumeroAgrement),
                CancellationToken.None);
            MessageIdentite = "Identité enregistrée.";
        }
        catch (AppelApiEchoueException ex)
        {
            MessageIdentite = ex.Message;
        }
        finally
        {
            EstEnCoursEnregistrementIdentite = false;
        }
    }

    // ---------- Secteur ----------
    //
    // Fixé une seule fois, à la création de l'établissement (Amorçage) :
    // jamais modifiable depuis Paramètres, affiché en lecture seule.

    private SecteurApi _secteur;
    private string? _logoUrlCharge;

    public bool SecteurEstPublic => _secteur == SecteurApi.Public;
    public string SecteurLibelle => _secteur == SecteurApi.Public ? "Public" : "Privé";

    // ---------- Cycles proposés (parametres.html:143-151, JS :737-753) ----------
    //
    // Interaction locale uniquement (aucun endpoint de désactivation
    // n'existe côté serveur) : pilote l'état activé/désactivé des 3 groupes
    // de niveaux de l'onglet Académique (H2, UC-017). Interface exposée
    // pour H2 : NE PAS renommer ces 3 propriétés une fois posées (brief H1).
    [ObservableProperty]
    public partial bool CyclePrimaireActif { get; set; }

    [ObservableProperty]
    public partial bool CycleCollegeActif { get; set; } = true;

    [ObservableProperty]
    public partial bool CycleLyceeActif { get; set; } = true;

    // ---------- Types d'enseignement actifs ----------
    //
    // Activation réelle et définitive par établissement (GET/POST
    // /api/etablissement-types-enseignement, même patron que
    // EtablissementCycleActif) : une fois activé, un type ne peut plus être
    // désactivé — l'action "Activer" devient un badge une fois faite,
    // jamais une case à décocher.

    [ObservableProperty]
    public partial bool TypeGeneralActif { get; set; }

    [ObservableProperty]
    public partial bool TypeProfessionnelActif { get; set; }

    [ObservableProperty]
    public partial bool EstEnCoursActivationTypeEnseignement { get; set; }

    [ObservableProperty]
    public partial string? ErreurTypeEnseignement { get; set; }

    private async Task ChargerTypesEnseignementAsync()
    {
        try
        {
            var actifs = await _serviceTypesEnseignement.ObtenirTypesEnseignementActifsAsync(CancellationToken.None);
            foreach (var actif in actifs)
            {
                if (actif.TypeEnseignement == TypeEnseignementApi.General) TypeGeneralActif = true;
                else TypeProfessionnelActif = true;
            }
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurTypeEnseignement = ex.Message;
        }
    }

    [RelayCommand]
    private Task ActiverTypeGeneralAsync() => ActiverTypeEnseignementAsync(TypeEnseignementApi.General);

    [RelayCommand]
    private Task ActiverTypeProfessionnelAsync() => ActiverTypeEnseignementAsync(TypeEnseignementApi.Professionnel);

    private async Task ActiverTypeEnseignementAsync(TypeEnseignementApi type)
    {
        if (type == TypeEnseignementApi.General && TypeGeneralActif) return;
        if (type == TypeEnseignementApi.Professionnel && TypeProfessionnelActif) return;

        EstEnCoursActivationTypeEnseignement = true;
        ErreurTypeEnseignement = null;
        try
        {
            await _serviceTypesEnseignement.ActiverTypeEnseignementAsync(new ActiverTypeEnseignementApiRequest(type), CancellationToken.None);
            if (type == TypeEnseignementApi.General) TypeGeneralActif = true;
            else TypeProfessionnelActif = true;
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurTypeEnseignement = ex.Message;
        }
        finally
        {
            EstEnCoursActivationTypeEnseignement = false;
        }
    }

    // =====================================================================
    // Onglet « Académique » (parametres.html:156-282) — Phase H2.
    // =====================================================================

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
    // Visible seulement si TypeProfessionnelActif : les filières (CAP, BEP,
    // BTS…) et leurs types se créent librement par établissement, la liste
    // exacte n'étant standardisée nulle part (Étude des besoins, partie 11).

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

    // =====================================================================
    // Onglet « Frais de scolarité » (parametres.html:284-349).
    // =====================================================================
    //
    // Grille réelle (GET/POST /api/grilles-tarifaires) : montant par défaut
    // pour une combinaison type de frais × période × secteur × type
    // d'enseignement. GrillesTarifaires reste une collection de projections
    // d'affichage (GrilleTarifaireLigne) pour ne pas modifier le DataTemplate
    // existant ; AjouterGrilleTarifaireAsync reconstruit la ligne après coup.
    public ObservableCollection<GrilleTarifaireLigne> GrillesTarifaires { get; } = [];

    public ObservableCollection<TypeFraisApiDto> TypesFraisDisponibles { get; } = [];
    public ObservableCollection<PeriodeFraisApiDto> PeriodesFraisDisponibles { get; } = [];

    [ObservableProperty]
    public partial TypeFraisApiDto? TypeFraisSelectionne { get; set; }

    [ObservableProperty]
    public partial PeriodeFraisApiDto? PeriodeFraisSelectionnee { get; set; }

    [ObservableProperty]
    public partial bool NouvelleGrilleSecteurEstPublic { get; set; } = true;

    [ObservableProperty]
    public partial bool NouvelleGrilleTypeEstGeneral { get; set; } = true;

    [ObservableProperty]
    public partial decimal? NouvelleGrilleMontant { get; set; }

    [ObservableProperty]
    public partial string? ErreurGrilleTarifaire { get; set; }

    [ObservableProperty]
    public partial bool EstEnCoursAjoutGrilleTarifaire { get; set; }

    [RelayCommand]
    private void DefinirNouvelleGrilleSecteurPublic() => NouvelleGrilleSecteurEstPublic = true;

    [RelayCommand]
    private void DefinirNouvelleGrilleSecteurPrive() => NouvelleGrilleSecteurEstPublic = false;

    [RelayCommand]
    private void DefinirNouvelleGrilleTypeGeneral() => NouvelleGrilleTypeEstGeneral = true;

    [RelayCommand]
    private void DefinirNouvelleGrilleTypeProfessionnel() => NouvelleGrilleTypeEstGeneral = false;

    private async Task ChargerGrillesTarifairesAsync()
    {
        try
        {
            TypesFraisDisponibles.Clear();
            foreach (var type in await _serviceTypesFrais.ObtenirTypesFraisAsync(CancellationToken.None)) TypesFraisDisponibles.Add(type);
            TypeFraisSelectionne = TypesFraisDisponibles.FirstOrDefault();

            PeriodesFraisDisponibles.Clear();
            foreach (var periode in await _servicePeriodesFrais.ObtenirPeriodesFraisAsync(CancellationToken.None)) PeriodesFraisDisponibles.Add(periode);
            PeriodeFraisSelectionnee = PeriodesFraisDisponibles.FirstOrDefault();

            GrillesTarifaires.Clear();
            foreach (var grille in await _serviceGrillesTarifaires.ObtenirGrillesTarifairesAsync(CancellationToken.None))
                GrillesTarifaires.Add(ProjeterGrilleTarifaire(grille));
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurGrilleTarifaire = ex.Message;
        }
    }

    private static GrilleTarifaireLigne ProjeterGrilleTarifaire(GrilleTarifaireApiDto grille) => new(
        grille.Id,
        $"{grille.TypeFraisNom} — {grille.PeriodeFraisLibelle}",
        grille.Secteur == SecteurApi.Public ? "Public" : "Privé",
        [grille.TypeEnseignement == TypeEnseignementApi.General ? "Général" : "Professionnel"],
        $"{grille.Montant:N0} FCFA".Replace(",", " "),
        grille.Montant);

    [RelayCommand]
    private async Task AjouterGrilleTarifaireAsync()
    {
        ErreurGrilleTarifaire = TypeFraisSelectionne is null ? "Sélectionnez un type de frais."
            : PeriodeFraisSelectionnee is null ? "Sélectionnez une période."
            : NouvelleGrilleMontant is null or <= 0 ? "Le montant doit être strictement positif."
            : null;
        if (ErreurGrilleTarifaire is not null) return;

        EstEnCoursAjoutGrilleTarifaire = true;
        try
        {
            var secteur = NouvelleGrilleSecteurEstPublic ? SecteurApi.Public : SecteurApi.Prive;
            var type = NouvelleGrilleTypeEstGeneral ? TypeEnseignementApi.General : TypeEnseignementApi.Professionnel;
            var montant = NouvelleGrilleMontant!.Value;

            var id = await _serviceGrillesTarifaires.CreerGrilleTarifaireAsync(
                new CreerGrilleTarifaireApiRequest(TypeFraisSelectionne!.Id, PeriodeFraisSelectionnee!.Id, secteur, type, montant),
                CancellationToken.None);

            GrillesTarifaires.Add(ProjeterGrilleTarifaire(new GrilleTarifaireApiDto(
                id, TypeFraisSelectionne.Id, TypeFraisSelectionne.Nom, PeriodeFraisSelectionnee!.Id, PeriodeFraisSelectionnee.Libelle,
                secteur, type, montant)));
            NouvelleGrilleMontant = null;
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurGrilleTarifaire = ex.Message;
        }
        finally
        {
            EstEnCoursAjoutGrilleTarifaire = false;
        }
    }

    /// <summary>"Modifier" (menu "…" de chaque grille) : ouvre la modale de
    /// changement de montant et recharge la liste si elle a été enregistrée.</summary>
    [RelayCommand]
    private async Task ModifierGrilleTarifaireAsync(GrilleTarifaireLigne grille)
    {
        var vm = new ModifierGrilleTarifaireViewModel(grille, _serviceGrillesTarifaires);
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        if (enregistre == true)
        {
            await ChargerGrillesTarifairesAsync();
        }
    }

    /// <summary>"Archiver" (menu "…" de chaque grille) : supprime
    /// logiquement la grille (DELETE /api/grilles-tarifaires/{id}), avec confirmation.</summary>
    [RelayCommand]
    private async Task ArchiverGrilleTarifaireAsync(GrilleTarifaireLigne grille)
    {
        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            "Archiver cette grille tarifaire ?",
            $"{grille.Nom} sera archivée et ne sera plus visible dans la liste.",
            ct => _serviceGrillesTarifaires.ArchiverGrilleTarifaireAsync(grille.Id, ct),
            texteConfirmer: "Archiver",
            destructif: true);

        if (confirme)
        {
            await ChargerGrillesTarifairesAsync();
        }
    }

    // =====================================================================
    // Onglet « Compte et sécurité » (renommé le 2026-09-21, ex-« Sécurité »).
    // =====================================================================

    // ---------- Mot de passe — réel (2026-09-21) ----------
    //
    // POST /api/utilisateurs/moi/mot-de-passe (self-service, cible toujours
    // l'utilisateur connecté). Les 3 champs sont bindés comme n'importe quel
    // formulaire de ce projet (même patron que AmorcageViewModel.MotDePasseAdmin) :
    // gardés en mémoire le temps de la requête HTTPS, jamais journalisés.

    [ObservableProperty]
    public partial string MotDePasseActuel { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? MotDePasseActuelErreur { get; set; }

    [ObservableProperty]
    public partial string NouveauMotDePasse { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NouveauMotDePasseErreur { get; set; }

    [ObservableProperty]
    public partial string ConfirmationNouveauMotDePasse { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? ConfirmationNouveauMotDePasseErreur { get; set; }

    [ObservableProperty]
    public partial bool EstEnCoursChangementMotDePasse { get; set; }

    [ObservableProperty]
    public partial string? MessageMotDePasse { get; set; }

    [RelayCommand]
    private async Task ChangerMotDePasseAsync()
    {
        MotDePasseActuelErreur = string.IsNullOrEmpty(MotDePasseActuel) ? "Saisissez votre mot de passe actuel." : null;
        NouveauMotDePasseErreur = NouveauMotDePasse.Length < 12 ? "Le nouveau mot de passe doit contenir au moins 12 caractères." : null;
        ConfirmationNouveauMotDePasseErreur = ConfirmationNouveauMotDePasse != NouveauMotDePasse ? "Les mots de passe ne correspondent pas." : null;
        if (MotDePasseActuelErreur is not null || NouveauMotDePasseErreur is not null || ConfirmationNouveauMotDePasseErreur is not null) return;

        EstEnCoursChangementMotDePasse = true;
        MessageMotDePasse = null;
        try
        {
            await _serviceUtilisateurs.ChangerMonMotDePasseAsync(
                new ChangerMotDePasseApiRequest(MotDePasseActuel, NouveauMotDePasse), CancellationToken.None);
            MessageMotDePasse = "Mot de passe mis à jour.";
            MotDePasseActuel = string.Empty;
            NouveauMotDePasse = string.Empty;
            ConfirmationNouveauMotDePasse = string.Empty;
        }
        catch (AppelApiEchoueException ex)
        {
            MessageMotDePasse = ex.Message;
        }
        finally
        {
            EstEnCoursChangementMotDePasse = false;
        }
    }

    // ---------- Postes synchronisés — réel (2026-09-21) ----------
    //
    // Remplace "Appareils connectés" (2 lignes littérales, un bouton
    // "Révoquer" sans commande) : ce concept de session de connexion révocable
    // n'existe pas côté serveur. L'entité réelle la plus proche est Appareil
    // (GET/POST /api/appareils), utilisée pour la synchronisation hors-ligne
    // — moins spectaculaire qu'une "session active", mais réel : dernière
    // synchronisation de chaque poste, sans action de révocation inventée.

    public ObservableCollection<AppareilApiDto> PostesSynchronises { get; } = [];

    [ObservableProperty]
    public partial string? ErreurPostesSynchronises { get; set; }

    private async Task ChargerPostesSynchronisesAsync()
    {
        try
        {
            var appareils = await _serviceAppareils.ObtenirAppareilsAsync(CancellationToken.None);
            PostesSynchronises.Clear();
            foreach (var appareil in appareils) PostesSynchronises.Add(appareil);
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurPostesSynchronises = ex.Message;
        }
    }

    // ---------- Journal d'audit — navigation réelle (2026-09-21) ----------

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    [RelayCommand]
    private void VoirJournalAudit() => NavigationDemandee?.Invoke(this, "journal-audit");

    // =====================================================================
    // Onglet « Apparence ».
    // =====================================================================

    /// <summary>Sélecteur de thème — réellement fonctionnel depuis le
    /// 2026-09-21 (recommandation UX/UI validée) : applique
    /// Application.Current.RequestedThemeVariant ET persiste le choix dans
    /// "preferences.json" (voir PreferencesLocales/App.axaml.cs), pour que le
    /// thème choisi survive au redémarrage — contrairement à
    /// client.settings.json (ConfigurationClient), qui porte des réglages
    /// "fixés une fois à l'installation", pas une préférence modifiable
    /// librement comme celle-ci.</summary>
    [ObservableProperty]
    public partial string ThemeSelectionne { get; set; } = PreferencesLocales.Charger().Theme;

    public bool ThemeEstClair => ThemeSelectionne == "light";
    public bool ThemeEstSombre => ThemeSelectionne == "dark";
    public bool ThemeEstSysteme => ThemeSelectionne == "system";

    partial void OnThemeSelectionneChanged(string value)
    {
        OnPropertyChanged(nameof(ThemeEstClair));
        OnPropertyChanged(nameof(ThemeEstSombre));
        OnPropertyChanged(nameof(ThemeEstSysteme));

        if (Application.Current is { } app)
        {
            app.RequestedThemeVariant = value switch
            {
                "light" => ThemeVariant.Light,
                "dark" => ThemeVariant.Dark,
                _ => ThemeVariant.Default,
            };
        }

        new PreferencesLocales(value).Enregistrer();
    }

    [RelayCommand]
    private void SelectionnerThemeClair() => ThemeSelectionne = "light";

    [RelayCommand]
    private void SelectionnerThemeSombre() => ThemeSelectionne = "dark";

    [RelayCommand]
    private void SelectionnerThemeSysteme() => ThemeSelectionne = "system";

    private readonly IEtablissementRepository _serviceEtablissement;
    private readonly IEtablissementTypeEnseignementRepository _serviceTypesEnseignement;
    private readonly ITypeFiliereRepository _serviceTypesFilieres;
    private readonly IFiliereRepository _serviceFilieres;
    private readonly ITypeFraisRepository _serviceTypesFrais;
    private readonly IPeriodeFraisRepository _servicePeriodesFrais;
    private readonly IGrilleTarifaireRepository _serviceGrillesTarifaires;
    private readonly IAnneeScolaireRepository _serviceAnneesScolaires;
    private readonly IPeriodeNotationRepository _servicePeriodesNotation;
    private readonly INiveauClasseRepository _serviceNiveauxClasses;
    private readonly ITypeEvaluationRepository _serviceTypesEvaluation;
    private readonly IUtilisateurRepository _serviceUtilisateurs;
    private readonly IAppareilRepository _serviceAppareils;

    public ParametresViewModel()
        : this(
            new ServiceEtablissementLocal(), new ServiceEtablissementTypesEnseignementLocal(), new ServiceTypesFilieresLocal(), new ServiceFilieresLocal(),
            new ServiceTypesFraisLocal(), new ServicePeriodesFraisLocal(), new ServiceGrillesTarifairesLocal(), new ServiceAnneesScolairesLocal(),
            new ServicePeriodesNotationLocal(), new ServiceNiveauxClassesLocal(), new ServiceTypesEvaluationLocal(), new ServiceUtilisateursLocal(),
            new ServiceAppareilsLocal())
    {
    }

    public ParametresViewModel(
        IEtablissementRepository serviceEtablissement, IEtablissementTypeEnseignementRepository serviceTypesEnseignement,
        ITypeFiliereRepository serviceTypesFilieres, IFiliereRepository serviceFilieres,
        ITypeFraisRepository serviceTypesFrais, IPeriodeFraisRepository servicePeriodesFrais, IGrilleTarifaireRepository serviceGrillesTarifaires,
        IAnneeScolaireRepository serviceAnneesScolaires, IPeriodeNotationRepository servicePeriodesNotation,
        INiveauClasseRepository serviceNiveauxClasses, ITypeEvaluationRepository serviceTypesEvaluation,
        IUtilisateurRepository serviceUtilisateurs, IAppareilRepository serviceAppareils)
    {
        _serviceEtablissement = serviceEtablissement;
        _serviceTypesEnseignement = serviceTypesEnseignement;
        _serviceTypesFilieres = serviceTypesFilieres;
        _serviceFilieres = serviceFilieres;
        _serviceTypesFrais = serviceTypesFrais;
        _servicePeriodesFrais = servicePeriodesFrais;
        _serviceGrillesTarifaires = serviceGrillesTarifaires;
        _serviceAnneesScolaires = serviceAnneesScolaires;
        _servicePeriodesNotation = servicePeriodesNotation;
        _serviceNiveauxClasses = serviceNiveauxClasses;
        _serviceTypesEvaluation = serviceTypesEvaluation;
        _serviceUtilisateurs = serviceUtilisateurs;
        _serviceAppareils = serviceAppareils;

        _ = ChargerEtablissementAsync();
        _ = ChargerTypesEnseignementAsync();
        _ = ChargerFilieresAsync();
        _ = ChargerAnneesScolairesAsync();
        _ = ChargerNiveauxClassesAsync();
        _ = ChargerTypesEvaluationAsync();
        _ = ChargerPostesSynchronisesAsync();
        _ = ChargerGrillesTarifairesAsync();
    }
}
