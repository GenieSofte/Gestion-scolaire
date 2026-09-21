using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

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
public partial class ParametresViewModel : ViewModelBase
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

    // ---------- 1. Année scolaire (:158-165) ----------

    [ObservableProperty]
    public partial DateTimeOffset? DebutAnneeScolaire { get; set; } = new DateTimeOffset(2026, 10, 1, 0, 0, 0, TimeSpan.Zero);

    [ObservableProperty]
    public partial DateTimeOffset? FinAnneeScolaire { get; set; } = new DateTimeOffset(2027, 6, 30, 0, 0, 0, TimeSpan.Zero);

    // ---------- Trimestres (:165-191, JS :755-798) ----------
    //
    // Les 3 lignes initiales EXACTES du HTML source (:169-184). L'abonnement
    // PropertyChanged par ligne (constructeur + Ajouter/RetirerTrimestre
    // ci-dessous) est le premier cas du projet où une collection observable
    // grandit/rétrécit réellement (contrairement à ElevesListeViewModel et
    // consorts, qui s'abonnent une fois pour toutes à une liste FIXE de
    // lignes construites au démarrage) : chaque ajout DOIT s'abonner, chaque
    // retrait DOIT se désabonner, sous peine de fuite mémoire (la ligne
    // retirée resterait référencée par le handler tant que le ViewModel vit).
    public ObservableCollection<TrimestreLigne> Trimestres { get; } =
    [
        new("Trimestre 1", new DateTimeOffset(2026, 10, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 12, 20, 0, 0, 0, TimeSpan.Zero)),
        new("Trimestre 2", new DateTimeOffset(2027, 1, 5, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2027, 3, 28, 0, 0, 0, TimeSpan.Zero)),
        new("Trimestre 3", new DateTimeOffset(2027, 4, 6, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2027, 6, 30, 0, 0, 0, TimeSpan.Zero)),
    ];

    /// <summary>field-error (:187) — Deux trimestres ne peuvent pas se
    /// chevaucher. Recalculée par <see cref="RecalculerChevauchementTrimestres"/>,
    /// traduction fidèle de checkTrimestresOverlap (JS :764-775) : SEULES les
    /// lignes dont Debut ET Fin sont renseignés entrent dans le calcul (une
    /// ligne partiellement vide, ex. tout juste ajoutée, est ignorée — elle
    /// ne peut donc jamais, à elle seule, déclencher un chevauchement).</summary>
    [ObservableProperty]
    public partial bool ChevauchementTrimestres { get; set; }

    private void AbonnerTrimestre(TrimestreLigne ligne) => ligne.PropertyChanged += SurChangementTrimestre;

    private void DesabonnerTrimestre(TrimestreLigne ligne) => ligne.PropertyChanged -= SurChangementTrimestre;

    private void SurChangementTrimestre(object? sender, PropertyChangedEventArgs e)
    {
        // JS :777-779 : seul un changement de date déclenche le recalcul
        // (trimestreList.addEventListener('change', ... input[type="date"])),
        // pas un changement de Nom.
        if (e.PropertyName == nameof(TrimestreLigne.Debut) || e.PropertyName == nameof(TrimestreLigne.Fin))
        {
            RecalculerChevauchementTrimestres();
        }
    }

    /// <summary>Traduction ligne à ligne de checkTrimestresOverlap (JS :764-775) :
    /// ranges = lignes complètes uniquement, puis comparaison de chaque paire
    /// (i, j) avec i &lt; j, arrêt dès le premier chevauchement trouvé.</summary>
    private void RecalculerChevauchementTrimestres()
    {
        var ranges = Trimestres
            .Where(t => t.Debut is not null && t.Fin is not null)
            .Select(t => (Debut: t.Debut!.Value, Fin: t.Fin!.Value))
            .ToList();

        var overlap = false;
        for (var i = 0; i < ranges.Count && !overlap; i++)
        {
            for (var j = i + 1; j < ranges.Count; j++)
            {
                if (ranges[i].Debut <= ranges[j].Fin && ranges[j].Debut <= ranges[i].Fin)
                {
                    overlap = true;
                    break;
                }
            }
        }

        ChevauchementTrimestres = overlap;
    }

    /// <summary>"Ajouter un trimestre" (:188-190, JS :781-791) : nom
    /// "Trimestre N" auto-numéroté, dates VIDES (le JS ne préremplit rien sur
    /// une ligne ajoutée, :787-788 — seuls les aria-label portent un numéro,
    /// jamais une valeur "value"). Pas de recalcul de chevauchement ici : le
    /// JS source n'en déclenche aucun à l'ajout (seul le "change" d'un champ
    /// date ou un retrait le fait, voir SurChangementTrimestre/
    /// RetirerTrimestre) — une ligne neuve à dates vides ne peut de toute
    /// façon jamais chevaucher quoi que ce soit.</summary>
    [RelayCommand]
    private void AjouterTrimestre()
    {
        var ligne = new TrimestreLigne($"Trimestre {Trimestres.Count + 1}", null, null);
        AbonnerTrimestre(ligne);
        Trimestres.Add(ligne);
    }

    /// <summary>Croix de retrait (:167-186, JS :792-798) : garde "au moins 1
    /// ligne" reproduite comme no-op DANS la commande (brief H2, option
    /// retenue) — pas d'IsEnabled/IsVisible sur le bouton, exactement comme
    /// le JS source ne désactive jamais le bouton lui-même, il ignore juste
    /// le clic (:794, "if (btn &amp;&amp; trimestreList.children.length > 1)").
    /// Recalcule le chevauchement APRÈS le retrait (JS :796) : une ligne
    /// retirée ne doit plus jamais compter.</summary>
    [RelayCommand]
    private void RetirerTrimestre(TrimestreLigne ligne)
    {
        if (Trimestres.Count <= 1) return;

        DesabonnerTrimestre(ligne);
        Trimestres.Remove(ligne);
        RecalculerChevauchementTrimestres();
    }

    // ---------- 2. Paramètres académiques (:194-222) ----------
    //
    // Les 3 champs texte scalaires (1-3 ci-dessous) n'ont aucune validation
    // ni interaction future connue, mais restent liés à des propriétés
    // string simples (brief H2) — même raisonnement qu'en H1 : conserver la
    // valeur tapée est le comportement attendu d'un formulaire de réglages,
    // même en l'absence de tout bouton de soumission sur cet écran.

    [ObservableProperty]
    public partial string SeuilMoyennePassage { get; set; } = "10 / 20";

    [ObservableProperty]
    public partial string DelaiJustificationAbsence { get; set; } = "5 jours";

    [ObservableProperty]
    public partial string CapaciteMaxClasse { get; set; } = "60 élèves";

    /// <summary>ToggleSwitch "Blocage du bulletin si impayé" (:211,
    /// "checked" par défaut dans le HTML) — PREMIÈRE utilisation réelle du
    /// ControlTheme ToggleSwitch (Resources/Controls/Selection.axaml, Phase
    /// A lot 1) dans tout le projet, IsChecked bindé en TwoWay implicite
    /// comme n'importe quel CheckBox.</summary>
    [ObservableProperty]
    public partial bool BlocageBulletinImpaye { get; set; } = true;

    /// <summary>SegmentedControl "Génération du matricule élève" (:213-219) :
    /// EXACTEMENT le même patron que Secteur ci-dessus (2 Button "secondary
    /// sm", Classes.pressed réutilisant "^.secondary.pressed", commandes sans
    /// paramètre) — Automatique pressé par défaut (:217,
    /// aria-pressed="true").</summary>
    [ObservableProperty]
    public partial bool MatriculeAutomatique { get; set; } = true;

    [RelayCommand]
    private void DefinirMatriculeAutomatique() => MatriculeAutomatique = true;

    [RelayCommand]
    private void DefinirMatriculeManuel() => MatriculeAutomatique = false;

    // ---------- 3. Niveaux scolaires (:224-260, JS :737-753, UC-017) ----------
    //
    // 13 propriétés bool (6 Primaire + 4 Collège + 3 Lycée), une par case à
    // cocher, plutôt que l'option (b) du brief (cases littérales non liées) :
    // le volume reste raisonnable une fois groupé par cycle, et c'est la
    // SEULE façon de reproduire réellement le décochage forcé du JS source
    // (sync(), :744-750 : "if (!toggle.checked) cb.checked = false") plutôt
    // que de se contenter du grisage visuel qu'IsEnabled=False donne déjà
    // gratuitement. Primaire décoché par défaut (cohérent avec
    // CyclePrimaireActif=false, H1) ; Collège et Lycée cochés (cohérent avec
    // CycleCollegeActif/CycleLyceeActif=true, H1).

    [ObservableProperty]
    public partial bool NiveauCiCoche { get; set; }

    [ObservableProperty]
    public partial bool NiveauCpCoche { get; set; }

    [ObservableProperty]
    public partial bool NiveauCe1Coche { get; set; }

    [ObservableProperty]
    public partial bool NiveauCe2Coche { get; set; }

    [ObservableProperty]
    public partial bool NiveauCm1Coche { get; set; }

    [ObservableProperty]
    public partial bool NiveauCm2Coche { get; set; }

    [ObservableProperty]
    public partial bool Niveau6emeCoche { get; set; } = true;

    [ObservableProperty]
    public partial bool Niveau5emeCoche { get; set; } = true;

    [ObservableProperty]
    public partial bool Niveau4emeCoche { get; set; } = true;

    [ObservableProperty]
    public partial bool Niveau3emeCoche { get; set; } = true;

    [ObservableProperty]
    public partial bool NiveauSecondeCoche { get; set; } = true;

    [ObservableProperty]
    public partial bool NiveauPremiereCoche { get; set; } = true;

    [ObservableProperty]
    public partial bool NiveauTerminaleCoche { get; set; } = true;

    /// <summary>Sync cycles→niveaux (JS :737-753) : ce hook complète la
    /// propriété CyclePrimaireActif déjà posée en H1 ci-dessus (le générateur
    /// CommunityToolkit cherche "On&lt;Nom&gt;Changed" n'importe où dans la
    /// classe partielle, même patron qu'OnOngletActifChanged en tête de
    /// fichier) — H1 n'a jamais eu besoin de ce hook, H2 est le premier lot à
    /// en dépendre. Ne décoche QUE quand le cycle se désactive (value ==
    /// false) : le JS source ne fait jamais l'inverse (recocher au
    /// réactivation, sync() ne s'exécute que sur l'évènement "change" du
    /// toggle lui-même, jamais pour re-cocher les niveaux).</summary>
    partial void OnCyclePrimaireActifChanged(bool value)
    {
        if (value) return;
        NiveauCiCoche = false;
        NiveauCpCoche = false;
        NiveauCe1Coche = false;
        NiveauCe2Coche = false;
        NiveauCm1Coche = false;
        NiveauCm2Coche = false;
    }

    partial void OnCycleCollegeActifChanged(bool value)
    {
        if (value) return;
        Niveau6emeCoche = false;
        Niveau5emeCoche = false;
        Niveau4emeCoche = false;
        Niveau3emeCoche = false;
    }

    partial void OnCycleLyceeActifChanged(bool value)
    {
        if (value) return;
        NiveauSecondeCoche = false;
        NiveauPremiereCoche = false;
        NiveauTerminaleCoche = false;
    }

    // ---------- 4. Types d'évaluation (:262-281) ----------

    public ObservableCollection<TypeEvaluationLigne> TypesEvaluation { get; } =
    [
        new("Interrogation", EstStandard: true),
        new("Devoir", EstStandard: true),
        new("Devoir commun", EstStandard: true),
        new("Devoir de maison", EstStandard: true),
        new("Composition", EstStandard: true),
        new("Examen", EstStandard: true),
    ];

    [ObservableProperty]
    public partial string NouveauTypeEvaluation { get; set; } = string.Empty;

    /// <summary>"Ajouter" (:277-279, JS :669-676) : Trim() puis no-op si vide
    /// (JS :671, "if (!label) { ...focus...; return; }" — le refocus n'a
    /// rien à reproduire côté Avalonia, seule l'absence d'ajout compte). Le
    /// toast de confirmation (JS :675, geniesoftToast) est HORS PÉRIMÈTRE
    /// (brief H2 : aucun système de toast n'existe encore dans le projet).</summary>
    [RelayCommand]
    private void AjouterTypeEvaluation()
    {
        var nom = NouveauTypeEvaluation.Trim();
        if (string.IsNullOrEmpty(nom)) return;

        TypesEvaluation.Add(new TypeEvaluationLigne(nom, EstStandard: false));
        NouveauTypeEvaluation = string.Empty;
    }

    /// <summary>Appelée par ParametresView.axaml.cs (SurRetraitTypeEvaluation)
    /// en réponse à Chip.Retire. PRÉCÉDENT du projet à noter pour les écrans
    /// futurs : c'est le premier Chip.Retire de tout GenieSoft qui retire un
    /// élément d'une VRAIE collection dynamique (ObservableCollection qui
    /// grandit/rétrécit), plutôt que de simplement masquer un filtre fixe via
    /// IsVisible=False (le patron de TOUS les Chip.Retire précédents du
    /// projet — MatieresListeView, ElevesListeView, PresencesView, etc. — un
    /// seul chip toujours présent dans l'arbre visuel, jamais retiré d'une
    /// liste).</summary>
    public void RetirerTypeEvaluation(TypeEvaluationLigne ligne) => TypesEvaluation.Remove(ligne);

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
        $"{grille.TypeFraisNom} — {grille.PeriodeFraisLibelle}",
        grille.Secteur == SecteurApi.Public ? "Public" : "Privé",
        [grille.TypeEnseignement == TypeEnseignementApi.General ? "Général" : "Professionnel"],
        $"{grille.Montant:N0} FCFA".Replace(",", " "));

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

            await _serviceGrillesTarifaires.CreerGrilleTarifaireAsync(
                new CreerGrilleTarifaireApiRequest(TypeFraisSelectionne!.Id, PeriodeFraisSelectionnee!.Id, secteur, type, montant),
                CancellationToken.None);

            GrillesTarifaires.Add(ProjeterGrilleTarifaire(new GrilleTarifaireApiDto(
                Guid.NewGuid(), TypeFraisSelectionne.Id, TypeFraisSelectionne.Nom, PeriodeFraisSelectionnee!.Id, PeriodeFraisSelectionnee.Libelle,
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

    // =====================================================================
    // Onglet « Sécurité » (parametres.html:351-393) — Phase H4 (DERNIER lot).
    // =====================================================================
    //
    // Mot de passe (:353-361) : 3 TextBox PasswordChar="•" INERTES côté vue
    // (ParametresView.axaml) — brief H4, décision 1 : AUCUNE propriété
    // ViewModel n'est posée ici, contrairement à la règle habituelle de tout
    // binder un champ de formulaire de réglages (ex. NomEtablissement
    // ci-dessus). Écart assumé et documenté volontairement : un mot de passe
    // ne doit jamais être conservé en clair, même à l'état "réglages". Le
    // bouton "Mettre à jour le mot de passe" (:360) est également INERTE :
    // pas de commande. Même traitement pour "Révoquer" (Appareils connectés,
    // :379) et "Consulter" (Journal d'audit, :390) : ni propriété ni
    // commande n'existent pour ces 2 boutons non plus, tout leur texte est
    // un littéral direct dans ParametresView.axaml.

    /// <summary>ToggleSwitch "Double authentification" (:365) — DÉCOCHÉ par
    /// défaut (pas d'attribut "checked" dans le HTML source, contrairement à
    /// "Blocage du bulletin" de H2 qui, lui, est coché par défaut). Aucun
    /// effet réel (aucun flux 2FA dans ce portage) : 3e usage réel du
    /// ControlTheme ToggleSwitch du projet (après BlocageBulletinImpaye,
    /// H2, et la coquille Selection.axaml elle-même, Phase A).</summary>
    [ObservableProperty]
    public partial bool DoubleAuthentificationActive { get; set; }

    // ---------- Appareils connectés (:368-382) ----------
    //
    // 2 lignes à structure DIFFÉRENTE (badge "Actif" à droite pour la 1ère,
    // bouton "Révoquer" pour la 2e) : écrites directement en XAML dans
    // ParametresView.axaml (2 Border Classes="device-row" à la main), PAS de
    // collection/modèle "AppareilConnecteLigne" — brief H4 : un
    // ItemsControl/DataTemplate unique n'apporterait rien pour seulement 2
    // lignes hétérogènes (même raisonnement que param-list en H2, ou que
    // GrillesTarifaires en H3 apportait au contraire pour 3 lignes
    // HOMOGÈNES) ; un modèle dédié pour 2 lignes jamais réutilisées ailleurs
    // dans le projet serait plus de code que le XAML littéral qu'il
    // remplacerait. Aucune propriété ViewModel ici : tout le texte de ces
    // 2 lignes (noms d'appareil, horodatages) est un littéral direct dans
    // la vue.

    // =====================================================================
    // Onglet « Apparence » (parametres.html:395-419) — Phase H4, DERNIER
    // onglet du DERNIER écran du portage complet du prototype (37 écrans).
    // =====================================================================

    /// <summary>Sélecteur de thème (:399-408, parametres.css:54-76).
    /// RÉELLEMENT interactif (brief H4, décision 2) : un theme-option actif
    /// à la fois, exactement comme le JS source pilote son propre état
    /// visuel is-selected — mais NE touche JAMAIS
    /// Application.Current.RequestedThemeVariant (décision déjà actée en H1,
    /// brief H1 décision 1 : un vrai changement de thème app-wide n'a jamais
    /// été vérifié visuellement sur les 40+ écrans déjà construits, hors
    /// périmètre d'une transcription d'écran). Défaut "system" (brief H4
    /// décision 3, JS :577-578 : "var saved = localStorage.getItem(...);
    /// var initial = saved || 'system';" — en l'absence de toute persistance
    /// réelle dans ce portage, "Système" est TOUJOURS l'état initial, jamais
    /// "Clair"/"Sombre").</summary>
    [ObservableProperty]
    public partial string ThemeSelectionne { get; set; } = "system";

    public bool ThemeEstClair => ThemeSelectionne == "light";
    public bool ThemeEstSombre => ThemeSelectionne == "dark";
    public bool ThemeEstSysteme => ThemeSelectionne == "system";

    /// <summary>Même patron EXACT qu'OnOngletActifChanged en tête de
    /// fichier : complète les 3 propriétés dérivées ci-dessus à chaque
    /// changement, pilotant Classes.selected="{Binding ThemeEst*}" sur
    /// chacun des 3 boutons de ParametresView.axaml.</summary>
    partial void OnThemeSelectionneChanged(string value)
    {
        OnPropertyChanged(nameof(ThemeEstClair));
        OnPropertyChanged(nameof(ThemeEstSombre));
        OnPropertyChanged(nameof(ThemeEstSysteme));
    }

    /// <summary>3 commandes sans paramètre plutôt qu'une seule commande
    /// paramétrée par string (brief H4, choix libre à documenter). Retenu :
    /// Secteur (H1, SecteurEstPublic) et Génération du matricule (H2,
    /// MatriculeAutomatique), les 2 seuls autres "groupes de boutons à état
    /// exclusif" du projet, sont TOUJOURS restés à des commandes sans
    /// paramètre malgré eux-mêmes réduits à 2 états — étendre EXACTEMENT ce
    /// même patron à 3 états garde un seul style d'écriture pour tout groupe
    /// de boutons à état exclusif de cette classe, plutôt que d'introduire,
    /// pour la toute dernière pièce du dernier écran du projet, un mécanisme
    /// de CommandParameter que ce patron précis n'a jamais utilisé jusqu'ici
    /// (CommandParameter existe bien ailleurs dans le projet — ex.
    /// RetirerTrimestre/RetirerTypeEvaluation ci-dessus — mais jamais pour un
    /// groupe de boutons à état exclusif comme celui-ci).</summary>
    [RelayCommand]
    private void SelectionnerThemeClair() => ThemeSelectionne = "light";

    [RelayCommand]
    private void SelectionnerThemeSombre() => ThemeSelectionne = "dark";

    [RelayCommand]
    private void SelectionnerThemeSysteme() => ThemeSelectionne = "system";

    /// <summary>Densité des tableaux (:411-418) : ComboBox 2 options, propriété
    /// int (0=Confortable, 1=Compacte) plutôt qu'une propriété string — le
    /// HTML ne porte aucune valeur "value" nommée sur les &lt;option&gt;,
    /// seul leur ORDRE compte (brief H4, décision 4, même raisonnement que
    /// "Pays" de H1 et "Mode de paiement"). Aucun effet réel : rien dans ce
    /// lot n'agit sur la densité effective d'un quelconque tableau du
    /// projet ; conserver la sélection tapée reste le comportement attendu
    /// d'un formulaire de réglages.</summary>
    [ObservableProperty]
    public partial int DensiteTableauIndex { get; set; }

    private readonly IEtablissementRepository _serviceEtablissement;
    private readonly IEtablissementTypeEnseignementRepository _serviceTypesEnseignement;
    private readonly ITypeFiliereRepository _serviceTypesFilieres;
    private readonly IFiliereRepository _serviceFilieres;
    private readonly ITypeFraisRepository _serviceTypesFrais;
    private readonly IPeriodeFraisRepository _servicePeriodesFrais;
    private readonly IGrilleTarifaireRepository _serviceGrillesTarifaires;

    public ParametresViewModel()
        : this(
            new ServiceEtablissement(), new ServiceEtablissementTypesEnseignement(), new ServiceTypesFilieres(), new ServiceFilieres(),
            new ServiceTypesFrais(), new ServicePeriodesFrais(), new ServiceGrillesTarifaires())
    {
    }

    public ParametresViewModel(
        IEtablissementRepository serviceEtablissement, IEtablissementTypeEnseignementRepository serviceTypesEnseignement,
        ITypeFiliereRepository serviceTypesFilieres, IFiliereRepository serviceFilieres,
        ITypeFraisRepository serviceTypesFrais, IPeriodeFraisRepository servicePeriodesFrais, IGrilleTarifaireRepository serviceGrillesTarifaires)
    {
        _serviceEtablissement = serviceEtablissement;
        _serviceTypesEnseignement = serviceTypesEnseignement;
        _serviceTypesFilieres = serviceTypesFilieres;
        _serviceFilieres = serviceFilieres;
        _serviceTypesFrais = serviceTypesFrais;
        _servicePeriodesFrais = servicePeriodesFrais;
        _serviceGrillesTarifaires = serviceGrillesTarifaires;

        foreach (var ligne in Trimestres)
        {
            AbonnerTrimestre(ligne);
        }

        _ = ChargerEtablissementAsync();
        _ = ChargerTypesEnseignementAsync();
        _ = ChargerFilieresAsync();
        _ = ChargerGrillesTarifairesAsync();
    }
}
