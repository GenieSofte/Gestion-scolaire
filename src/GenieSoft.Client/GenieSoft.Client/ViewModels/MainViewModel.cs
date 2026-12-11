using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Auth;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.Views;
using GenieSoft.Client.Views.Auth;
using GenieSoft.Client.Views.Classes;
using GenieSoft.Client.Views.Documents;
using GenieSoft.Client.Views.Eleves;
using GenieSoft.Client.Views.EmploiDuTemps;
using GenieSoft.Client.Views.Enseignants;
using GenieSoft.Client.Views.Etats;
using GenieSoft.Client.Views.Examens;
using GenieSoft.Client.Views.Finances;
using GenieSoft.Client.Views.Inscriptions;
using GenieSoft.Client.Views.JournalAudit;
using GenieSoft.Client.Views.Matieres;
using GenieSoft.Client.Views.Notes;
using GenieSoft.Client.Views.Parametres;
using GenieSoft.Client.Views.Portails;
using GenieSoft.Client.Views.Presences;
using GenieSoft.Client.Views.Stages;
using GenieSoft.Client.Views.Statistiques;
using GenieSoft.Client.Views.Utilisateurs;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels;

/// <summary>
/// <see cref="Ecrans"/> est le moteur réel de navigation (redirection
/// post-connexion, post-changement-de-mot-de-passe, et les 16 clés de
/// sidebar réellement routées via <see cref="AppShell.NavigationDemandee"/>
/// ci-dessous) : cliquer un nav-item dans un écran enveloppé d'un AppShell
/// ramène à l'écran canonique de cette section (toujours reconstruit à neuf,
/// jamais mis en cache). Toujours pas de pile d'historique ni de retour
/// arrière : chaque clic sidebar est une redirection plein écran vers la
/// racine de sa section, jamais une navigation hiérarchique.
///
/// Aucun sélecteur d'écran visible : Connexion est le seul point d'entrée
/// possible, en Debug comme en Release (2026-10-07/08, fermeture du
/// contournement d'authentification puis retrait complet du ComboBox de
/// démonstration qui restait visible en Debug — voir RAPPORT.md §70).
/// </summary>
public partial class MainViewModel : ViewModelBase
{
    /// <param name="Nom">Libellé affiché dans le sélecteur.</param>
    /// <param name="Fabrique">Construit une instance fraîche de l'écran —
    /// jamais mise en cache : ces écrans de démonstration n'ont pas besoin de
    /// conserver leur état d'une sélection à l'autre.</param>
    public sealed record EntreeEcran(string Nom, Func<object> Fabrique);

    public IReadOnlyList<EntreeEcran> Ecrans { get; }

    /// <summary>Construit <see cref="Ecrans"/> — assignée depuis le constructeur (pas un
    /// initialiseur de champ) uniquement parce que l'entrée "Poste bloqué" (Tâche 10,
    /// licence d'appareil) a besoin de fermer sur <see cref="_connexionAbonnee"/>, un champ
    /// d'instance : un initialiseur de champ ne peut référencer aucun membre d'instance,
    /// même via une fermeture jamais invoquée avant la fin de la construction (CS0236).</summary>
    private IReadOnlyList<EntreeEcran> ConstruireEcrans() =>
    [
        new("Galerie de tokens", () => new GalerieTokensView { DataContext = new GalerieTokensViewModel() }),
        new("Connexion", () => new ConnexionView()),
        new("Provisionner un établissement", () => new AmorcageView()),
        new("Mot de passe oublié", () => new MotDePasseOublieView()),
        new("Rattachement du poste", () => new RattachementPosteView()),
        new("Première connexion", () => new PremiereConnexionView()),
        new("Conditions d'utilisation", () => new ConditionsUtilisationView()),
        new("Coquille (démo)", () => new ShellDemoView()),
        new("Primitives graphiques (démo)", () => new PrimitivesGraphiquesDemoView { DataContext = new PrimitivesGraphiquesDemoViewModel() }),
        new("Tableau de bord", () => new AppShell { NavActif = "tableau-de-bord", Content = new TableauDeBordView() }),
        new("Tableau de bord enseignant", () => new AppShell { NavActif = "enseignants", Content = new TableauDeBordEnseignantView() }),
        new("Élèves", () => new AppShell { NavActif = "eleves", Content = new ElevesListeView() }),
        new("Fiche élève", () => new AppShell { NavActif = "eleves", Content = new ElevesFicheView() }),
        new("Nouvel élève", () => new AppShell { NavActif = "eleves", Content = new ElevesNouveauView() }),
        new("Nouvelle inscription", () => new AppShell { NavActif = "eleves", Content = new InscriptionsNouveauView() }),
        new("Enseignants", () => new AppShell { NavActif = "enseignants", Content = new EnseignantsListeView() }),
        new("Fiche enseignant", () => new AppShell { NavActif = "enseignants", Content = new EnseignantsFicheView() }),
        new("Nouvel enseignant", () => new AppShell { NavActif = "enseignants", Content = new EnseignantsNouveauView() }),
        new("Classes", () => new AppShell { NavActif = "classes", Content = new ClassesListeView() }),
        new("Fiche classe", () => new AppShell { NavActif = "classes", Content = new ClassesFicheView() }),
        new("Nouvelle classe", () => new AppShell { NavActif = "classes", Content = new ClassesNouveauView() }),
        // Module Emploi du temps refondu le 2026-09-21 (recommandation UX/UI
        // validée) : un seul écran désormais (grille horaire, classe ET
        // enseignant réunis via un sélecteur de mode), qui remplace les deux
        // entrées séparées "Emploi du temps (classe)"/"Emploi du temps
        // (enseignant)" d'origine — et gagne enfin son propre item de
        // sidebar ("emploi-du-temps", voir Controls/AppShell.cs) en plus des
        // deux points d'entrée contextuels déjà existants (menu "…" d'une
        // fiche Classe/Enseignant, toujours câblés sur les mêmes clés
        // "classes-emploi-du-temps"/"enseignants-emploi-du-temps" plus bas).
        new("Emploi du temps", () => new AppShell { NavActif = "emploi-du-temps", Content = new EmploiDuTempsView() }),
        // Module Gestion des stages (2026-09-21, recommandation UX/UI
        // validée) : "stages" est un vrai item de sidebar dédié (voir
        // Controls/AppShell.cs), d'où NavActif="stages" ici.
        new("Stages", () => new AppShell { NavActif = "stages", Content = new StagesListeView() }),
        new("Matières", () => new AppShell { NavActif = "matieres", Content = new MatieresListeView() }),
        new("Fiche matière", () => new AppShell { NavActif = "matieres", Content = new MatieresFicheView() }),
        new("Nouvelle matière", () => new AppShell { NavActif = "matieres", Content = new MatieresNouveauView() }),
        new("Utilisateurs", () => new AppShell { NavActif = "utilisateurs", Content = new UtilisateursListeView() }),
        new("Fiche utilisateur", () => new AppShell { NavActif = "utilisateurs", Content = new UtilisateursFicheView() }),
        new("Nouvel utilisateur", () => new AppShell { NavActif = "utilisateurs", Content = new UtilisateursNouveauView() }),
        // Tâche F2 (Phase F, écrans opérationnels) : "presences" est déjà un
        // item de nav dédié (AppShell.GroupesParDefaut, groupe "Suivi"), donc
        // NavActif="presences" ici, contrairement à l'emploi du temps
        // ci-dessus qui réutilise "classes"/"enseignants".
        new("Présences", () => new AppShell { NavActif = "presences", Content = new PresencesView() }),
        // Tâche F3 (Phase F, écrans opérationnels) : "notes" est déjà un item
        // de nav dédié (AppShell.GroupesParDefaut, groupe "Suivi"), même
        // convention que "Présences" ci-dessus.
        new("Notes & bulletins", () => new AppShell { NavActif = "notes", Content = new NotesView() }),
        // Tâche E4 (dashboards/portails, dernier lot de la Phase E) : PAS
        // enveloppés dans AppShell, ces deux écrans ont leur propre coquille
        // (PortalShell) — voir Views/Portails/*.
        new("Portail parent", () => new PortailParentView()),
        new("Portail élève", () => new PortailEleveView()),
        // Tâche F4 (Phase F, écrans opérationnels, dernier écran de la
        // phase) : "examens" est déjà un item de nav dédié
        // (AppShell.GroupesParDefaut, groupe "Suivi"), même convention que
        // "Présences"/"Notes & bulletins" ci-dessus.
        new("Examens nationaux", () => new AppShell { NavActif = "examens", Content = new ExamensView() }),
        // Tâche F5 (Phase F, écrans opérationnels, dernier écran de la
        // phase) : "finances" est déjà un item de nav dédié
        // (AppShell.GroupesParDefaut, groupe "Administration"), même
        // convention que "Présences"/"Notes & bulletins"/"Examens
        // nationaux" ci-dessus.
        new("Finances", () => new AppShell { NavActif = "finances", Content = new FinancesView() }),
        // Tâche F6 (Phase F, écrans opérationnels, dernier écran de la
        // phase) : "statistiques" est déjà un item de nav dédié
        // (AppShell.GroupesParDefaut, groupe "Administration"), même
        // convention que "Présences"/"Notes & bulletins"/"Examens
        // nationaux"/"Finances" ci-dessus.
        new("Statistiques", () => new AppShell { NavActif = "statistiques", Content = new StatistiquesView() }),
        // Tâche F7 (Phase F, dernier écran du lot P2a) : catalogue de
        // référence interne (5 démonstrations d'état-limite système), sans
        // équivalent dans aucune section sidebar-nav de la maquette source
        // (contrairement à tous les écrans précédents, qui réutilisent soit
        // leur propre item dédié soit celui de l'écran parent le plus
        // proche, ex. "Emploi du temps" ci-dessus). NavActif omis
        // délibérément plutôt que de forcer un rattachement arbitraire (ex.
        // "parametres") qui suggérerait à tort que cet écran vit sous
        // Paramètres : AppShell.NavActif est nullable (Controls/AppShell.cs)
        // et tolère l'absence de surlignage actif.
        new("États limites", () => new AppShell { Content = new EtatsView() }),
        // Tâche F8 (Phase F, écrans opérationnels, DERNIER écran de la
        // phase) : journal-audit.html se dit lui-même "accessible depuis
        // Paramètres" (fil d'Ariane "Paramètres" / "Journal d'audit",
        // journal-audit.html:78-82) et la maquette source marque même le
        // nav-item "Paramètres" is-active pour cet écran (journal-audit.
        // html:51) — mais aucun ParametresView n'existe encore côté
        // Avalonia à ce stade du portage : rattacher NavActif="parametres"
        // ferait pointer le surlignage de sidebar vers un écran qui
        // n'existe pas, contrairement à "Emploi du temps" ci-dessus qui
        // réutilise la clé d'un écran RÉELLEMENT construit (ClassesListeView/
        // EnseignantsListeView). NavActif omis, même choix qu'États
        // limites/F7 : AppShell.NavActif est nullable (Controls/AppShell.cs)
        // et tolère l'absence de surlignage actif.
        // Mise à jour du 2026-10-15 (RAPPORT.md §102) : le commentaire ci-dessus est périmé — ParametresView existe, le journal s'ouvre depuis son onglet « Compte et sécurité » et la
        // barre latérale surligne donc « Paramètres » (NavActif) ; « Retour aux paramètres » rouvre cet onglet.
        new("Journal d'audit", () => new AppShell { NavActif = "parametres", Content = new JournalAuditView() }),
        // Tâche G1 (Phase G, documents imprimables, PREMIER écran de la
        // phase) : "documents" est déjà un item de nav dédié
        // (AppShell.GroupesParDefaut, groupe "Administration"), même
        // convention que "Présences"/"Notes & bulletins"/"Examens
        // nationaux"/"Finances"/"Statistiques" ci-dessus. Ce répertoire liste
        // les documents déjà générés (bulletins, reçus, cartes scolaires,
        // certificats) — les documents imprimables individuels eux-mêmes
        // viendront dans les tâches G2-G5 suivantes.
        new("Documents", () => new AppShell { NavActif = "documents", Content = new DocumentsView() }),
        // Tâche G2 (Phase G, documents imprimables) : PREMIER vrai document
        // imprimable de la phase (documents.html/G1 n'était que le
        // répertoire). Accessible depuis la fiche élève (bouton "Voir le
        // bulletin complet" d'ElevesFicheView, à câbler plus tard), jamais
        // depuis un item de menu dédié — d'où NavActif="eleves", même
        // convention que "Emploi du temps (classe)"/F1 ci-dessus qui
        // réutilise "classes".
        new("Bulletin", () => new AppShell { NavActif = "eleves", Content = new BulletinView() }),
        // Tâche G3 (Phase G, documents imprimables) : document imprimable le
        // plus simple de toute la Phase G — réutilise INTÉGRALEMENT les
        // patrons doc-sheet/doc-letterhead/doc-info-grid (Phase F1) et
        // doc-signatures (Phase G2). Accessible depuis la fiche élève
        // (bouton "Voir le reçu" d'ElevesFicheView, à câbler plus tard),
        // jamais depuis un item de menu dédié — d'où NavActif="eleves", même
        // convention que "Bulletin"/G2 ci-dessus.
        new("Reçu", () => new AppShell { NavActif = "eleves", Content = new RecuView() }),
        // Tâche G4 (Phase G, documents imprimables) : document imprimable le
        // plus simple de toute la Phase G — réutilise INTÉGRALEMENT les
        // patrons doc-sheet/doc-letterhead (Phase F1) et doc-signature-line
        // SEUL (Phase G2, pas doc-signatures : un seul signataire ici).
        // Accessible depuis la fiche élève (bouton "Certificat de
        // scolarité" d'ElevesFicheView, à câbler plus tard), jamais depuis
        // un item de menu dédié — d'où NavActif="eleves", même convention
        // que "Bulletin"/G2 et "Reçu"/G3 ci-dessus.
        new("Certificat", () => new AppShell { NavActif = "eleves", Content = new CertificatView() }),
        // Tâche G5 (Phase G, documents imprimables, DERNIER écran de la
        // phase) : introduit le patron .id-card* (carte ~CR80), entièrement
        // NOUVEAU et page-scoped (carte-scolaire.css:1-5) — contrairement à
        // Bulletin/Reçu/Certificat ci-dessus, ne réutilise PAS DocSheet.
        // Accessible depuis la fiche élève (bouton "Carte scolaire"
        // d'ElevesFicheView, à câbler plus tard), jamais depuis un item de
        // menu dédié — d'où NavActif="eleves", même convention que
        // "Bulletin"/G2, "Reçu"/G3 et "Certificat"/G4 ci-dessus.
        new("Carte scolaire", () => new AppShell { NavActif = "eleves", Content = new CarteScolaireView() }),
        // Lot 3 de la carte scolaire (RAPPORT.md §127.6-C) : les cartes d'une classe ou des élèves cochés dans la liste, ouvert depuis la liste des
        // élèves (« Générer les cartes ») ou la carte d'un élève (« Cartes de la classe ») ; contexte : ContexteCartesClasse.
        new("Cartes de la classe", () => new AppShell { NavActif = "eleves", Content = new CartesClasseView() }),
        // Lot 6 de la carte scolaire (RAPPORT.md §127.7) : vérifier une carte présentée par un élève (douchette ou saisie), depuis la liste des élèves.
        new("Vérifier une carte", () => new AppShell { NavActif = "eleves", Content = new VerificationCarteView() }),
        // Tâche H1 (Phase H, dernier écran de tout le portage, PREMIER lot
        // des 4 dispatchables H1-H4) : "parametres" est déjà un item de nav
        // dédié (AppShell.GroupesParDefaut, groupe "Système") — contrairement
        // aux documents de Phase G ci-dessus qui n'étaient accessibles que
        // depuis une fiche, ParametresView est un VRAI item de menu, d'où
        // NavActif="parametres" ici (jusqu'ici omis pour Journal d'audit,
        // faute d'écran réel à pointer — voir son commentaire ci-dessus).
        new("Paramètres", () => new AppShell { NavActif = "parametres", Content = new ParametresView() }),
        // Nouvel écran (2026-09-24, voir
        // docs/superpowers/specs/2026-09-24-anomalies-synchronisation-design.md) :
        // "anomalies-synchronisation" est un vrai item de nav dédié
        // (AppShell.GroupesParDefaut, groupe "Système"), même convention que
        // "Présences"/"Notes & bulletins"/"Examens nationaux"/"Finances"/
        // "Statistiques"/"Documents"/"Paramètres" ci-dessus. V1 "Conflits"
        // seulement — la Quarantaine (ChangementSortant) attend un
        // repository local côté Sidikou.
        new("Anomalies de synchronisation", () => new AppShell { NavActif = "anomalies-synchronisation", Content = new AnomaliesSynchronisationView() }),
        // Tâche 10 (licence d'appareil, voir
        // docs/superpowers/specs/2026-10-12-licence-appareil-design.md) : écran plein
        // substitué au tableau de bord par SurConnexionReussie quand
        // ConnexionViewModel.EstAppareilBloque est vrai — jamais un item de sidebar (pas
        // d'AppShell ici), même convention que "Portail élève"/"Portail parent" ci-dessus
        // (écran autonome avec sa propre coquille/absence de coquille).
        new("Poste bloqué", () =>
        {
            var blocage = new AppareilBloqueViewModel(
                _connexionAbonnee?.MessageBlocageAppareil ?? MotifBlocageLicence.MessageRefus,
                _connexionAbonnee?.TitreBlocageAppareil);
            blocage.RetourConnexionDemande += SurConditionsRefusees;
            return new AppareilBloqueView { DataContext = blocage };
        }),
        // Suspension d'établissement (voir
        // docs/superpowers/specs/2026-10-13-suspension-etablissement-design.md) : écran
        // plein substitué à la connexion par SurEtablissementSuspendu quand
        // ConnexionViewModel.EstEtablissementSuspendu est vrai — même convention que
        // "Poste bloqué" ci-dessus (pas un item de sidebar, pas d'AppShell), mais pour un
        // évènement DISTINCT (EtablissementSuspendu), déclenché depuis SeConnecter
        // lui-même, avant toute connexion réussie.
        new("Établissement suspendu", () =>
        {
            var suspension = new EtablissementSuspenduViewModel(_connexionAbonnee?.MessageSuspensionEtablissement ?? "Cet établissement est suspendu. Contactez le support.");
            suspension.RetourConnexionDemande += SurConditionsRefusees;
            return new EtablissementSuspenduView { DataContext = suspension };
        }),
    ];

    /// <summary>Les 16 clés de sidebar (Controls/AppShell.cs,
    /// GroupesParDefaut) associées à l'entrée de <see cref="Ecrans"/> qui EST
    /// l'écran canonique de cette section — chaque clé a exactement une
    /// entrée correspondante ci-dessus (ex. "eleves" -&gt; "Élèves", jamais
    /// "Fiche élève" ni "Nouvel élève", qui réutilisent la même clé pour leur
    /// propre NavActif sans en être la racine). Construite par référence
    /// directe aux mêmes objets EntreeEcran que Ecrans (pas une copie de leur
    /// Fabrique) : un futur renommage de libellé casserait ce lookup au
    /// démarrage plutôt que de router silencieusement vers le mauvais
    /// écran — échec bruyant préféré à une régression muette pour un mapping
    /// qui ne doit de toute façon changer qu'en même temps que Ecrans
    /// lui-même.</summary>
    private readonly Dictionary<string, EntreeEcran> _ecranParCleNav;

    /// <summary>AppShell actuellement affiché par <see cref="EcranActuel"/>,
    /// ou null si l'écran courant n'en enveloppe aucun (Auth, Portails,
    /// démos) — conservé uniquement pour pouvoir se désabonner proprement de
    /// son NavigationDemandee au prochain changement d'écran (voir
    /// OnEcranActuelChanged).</summary>
    private AppShell? _appShellAbonne;

    /// <summary>ConnexionViewModel actuellement affiché par
    /// <see cref="EcranActuel"/>, ou null sinon — même raison d'être et même
    /// cycle de vie que <see cref="_appShellAbonne"/>, pour ConnexionReussie
    /// plutôt que NavigationDemandee.</summary>
    private ConnexionViewModel? _connexionAbonnee;

    /// <summary>PremiereConnexionViewModel actuellement affiché par
    /// <see cref="EcranActuel"/>, ou null sinon — même raison d'être et même
    /// cycle de vie que <see cref="_connexionAbonnee"/>, pour
    /// MotDePasseDefini plutôt que ConnexionReussie.</summary>
    private PremiereConnexionViewModel? _premiereConnexionAbonnee;

    private ConditionsUtilisationViewModel? _conditionsAbonnees;

    /// <summary>MotDePasseOublieViewModel actuellement affiché, ou null — même cycle de vie que <see cref="_connexionAbonnee"/>.</summary>
    private MotDePasseOublieViewModel? _motDePasseOublieAbonne;
    private RattachementPosteViewModel? _rattachementAbonne;

    /// <summary>Contenu actuellement affiché (le DataContext de AppShell.Content)
    /// qui expose <see cref="IDemandeNavigation"/>, ou null sinon — même
    /// raison d'être et même cycle de vie que <see cref="_appShellAbonne"/>,
    /// pour le bouton "Nouveau X" d'un écran de liste. Traité par le MÊME
    /// gestionnaire que AppShell.NavigationDemandee (SurNavigationDemandee) :
    /// les deux sources partagent exactement le même contrat (une clé de
    /// <see cref="_ecranParCleNav"/>).</summary>
    private IDemandeNavigation? _contenuAbonne;

    [ObservableProperty]
    public partial EntreeEcran? EcranSelectionne { get; set; }

    [ObservableProperty]
    public partial object? EcranActuel { get; set; }

    /// <summary>Relai en lecture de ServiceModal.Instance.ModalActif — voir
    /// docs/superpowers/specs/2026-09-18-modal-host-avalonia-design.md. Pas
    /// un [ObservableProperty] : la valeur vit dans ServiceModal, ce
    /// relai se contente de notifier MainView quand elle change.</summary>
    public object? ModalActif => ServiceModal.Instance.ModalActif;

    /// <summary>AUDIT S-2 : écran de verrouillage en cours, ou null. Voir <see cref="VerifierInactivite"/>.</summary>
    [ObservableProperty]
    public partial VerrouillageViewModel? Verrouillage { get; set; }

    /// <summary>Remplaçables par les tests, comme le reste des dépendances du poste.</summary>
    public SurveillanceInactivite Inactivite { get; set; } = new(SurveillanceInactivite.DelaiParDefaut, () => DateTime.UtcNow);

    public IServiceReverificationMotDePasse Reverification { get; set; } = new ServiceReverificationMotDePasse();

    public IServiceSessionPersistante SessionPersistante { get; set; } = new ServiceSessionPersistante();

    private Task<Guid?> _resterConnecteMisDeCote = Task.FromResult<Guid?>(null);

    /// <summary>Contrôle d'abord le délai : au réveil du poste, le premier mouvement de souris arrive avant le contrôle périodique.</summary>
    public void SignalerActivite()
    {
        VerifierInactivite();
        if (Verrouillage is null) Inactivite.Signaler();
    }

    /// <summary>Appelée à intervalle régulier par MainView. Le temps passé sans session (écran de connexion) ne compte pas.</summary>
    public void VerifierInactivite()
    {
        if (!SessionUtilisateur.EstConnecte)
        {
            Inactivite.Signaler();
            Verrouillage = null;
            return;
        }

        if (Verrouillage is not null || !Inactivite.EstExpiree) return;

        var verrouillage = new VerrouillageViewModel(Reverification, SessionUtilisateur.NomComplet ?? string.Empty);
        verrouillage.Deverrouille += SurDeverrouillage;
        verrouillage.DeconnexionDemandee += SurDeconnexionDepuisVerrouillage;
        Verrouillage = verrouillage;
        _resterConnecteMisDeCote = RetirerResterConnecteAsync();
    }

    /// <summary>Sinon, fermer et relancer l'application contournerait le verrouillage. Rendu au déverrouillage.</summary>
    private async Task<Guid?> RetirerResterConnecteAsync()
    {
        var utilisateurId = await SessionPersistante.LireAsync(CancellationToken.None);
        SessionPersistante.Effacer();
        return utilisateurId;
    }

    private async void SurDeverrouillage(object? sender, EventArgs e)
    {
        Inactivite.Signaler();
        Verrouillage = null;
        if (await _resterConnecteMisDeCote is { } utilisateurId)
        {
            await SessionPersistante.EnregistrerAsync(utilisateurId, CancellationToken.None);
        }
    }

    private void SurDeconnexionDepuisVerrouillage(object? sender, EventArgs e)
    {
        Verrouillage = null;
        ServiceModal.Instance.ModalActif = null;   // une boîte restée ouverte derrière le verrou ne doit pas réapparaître sur la connexion
        SurConditionsRefusees(sender, e);
    }

    public MainViewModel()
    {
        Ecrans = ConstruireEcrans();

        _ecranParCleNav = new Dictionary<string, EntreeEcran>
        {
            ["tableau-de-bord"] = TrouverEcran("Tableau de bord"),
            ["eleves"] = TrouverEcran("Élèves"),
            ["enseignants"] = TrouverEcran("Enseignants"),
            ["classes"] = TrouverEcran("Classes"),
            ["emploi-du-temps"] = TrouverEcran("Emploi du temps"),
            ["stages"] = TrouverEcran("Stages"),
            ["matieres"] = TrouverEcran("Matières"),
            ["notes"] = TrouverEcran("Notes & bulletins"),
            ["presences"] = TrouverEcran("Présences"),
            ["examens"] = TrouverEcran("Examens nationaux"),
            ["finances"] = TrouverEcran("Finances"),
            ["documents"] = TrouverEcran("Documents"),
            ["statistiques"] = TrouverEcran("Statistiques"),
            ["utilisateurs"] = TrouverEcran("Utilisateurs"),
            ["parametres"] = TrouverEcran("Paramètres"),
            ["anomalies-synchronisation"] = TrouverEcran("Anomalies de synchronisation"),
            // Rebranchement du 2026-09-21 (refonte Paramètres) : le bouton
            // "Consulter" de l'onglet Sécurité navigue enfin réellement vers
            // cet écran (jusqu'ici accessible seulement via son item de nav
            // dédié, sans lien entrant depuis Paramètres malgré l'intention
            // d'origine du prototype — voir le commentaire de "Journal
            // d'audit" ci-dessous).
            ["journal-audit"] = TrouverEcran("Journal d'audit"),
            // Clés supplémentaires, pas des sections de sidebar : le bouton
            // "Nouveau X" d'un écran de liste (IDemandeNavigation) demande
            // par ces clés, jamais un nav-item — voir OnEcranActuelChanged.
            ["eleves-nouveau"] = TrouverEcran("Nouvel élève"),
            ["eleves-inscription"] = TrouverEcran("Nouvelle inscription"),
            ["eleves-fiche"] = TrouverEcran("Fiche élève"),
            ["eleves-carte-scolaire"] = TrouverEcran("Carte scolaire"),
            ["eleves-cartes-classe"] = TrouverEcran("Cartes de la classe"),
            ["eleves-verifier-carte"] = TrouverEcran("Vérifier une carte"),
            ["eleves-certificat"] = TrouverEcran("Certificat"),
            ["enseignants-nouveau"] = TrouverEcran("Nouvel enseignant"),
            ["enseignants-fiche"] = TrouverEcran("Fiche enseignant"),
            // Repointées le 2026-09-21 (refonte Emploi du temps) vers l'écran
            // unifié unique — le contexte transmis (ContexteEmploiDuTempsClasse/
            // ContexteEmploiDuTempsEnseignant.Prochain, posé juste avant cette
            // navigation par ClassesFicheViewModel/EnseignantsFicheViewModel)
            // décide lui-même du mode et de la présélection à l'ouverture.
            ["enseignants-emploi-du-temps"] = TrouverEcran("Emploi du temps"),
            ["enseignants-tableau-de-bord"] = TrouverEcran("Tableau de bord enseignant"),
            // Portails Élève/Parent (câblage sur données réelles,
            // 2026-09-24) : accès ADMIN uniquement depuis la Fiche Élève
            // (menu "…", VoirPortailEleveCommand/VoirPortailParentCommand) —
            // PAS un self-service élève/parent, toujours hors périmètre.
            // Réutilisent les entrées Ecrans "Portail élève"/"Portail
            // parent" déjà existantes (sélecteur de démonstration).
            ["eleves-portail-eleve"] = TrouverEcran("Portail élève"),
            ["eleves-portail-parent"] = TrouverEcran("Portail parent"),
            ["classes-nouveau"] = TrouverEcran("Nouvelle classe"),
            ["classes-fiche"] = TrouverEcran("Fiche classe"),
            ["classes-emploi-du-temps"] = TrouverEcran("Emploi du temps"),
            ["matieres-nouveau"] = TrouverEcran("Nouvelle matière"),
            ["matieres-fiche"] = TrouverEcran("Fiche matière"),
            ["bulletin"] = TrouverEcran("Bulletin"),
            ["recu"] = TrouverEcran("Reçu"),
            ["utilisateurs-nouveau"] = TrouverEcran("Nouvel utilisateur"),
            ["utilisateurs-fiche"] = TrouverEcran("Fiche utilisateur"),
            ["premiere-connexion"] = TrouverEcran("Première connexion"),
            [AiguillageApresConnexion.CleConditions] = TrouverEcran("Conditions d'utilisation"),
            ["connexion"] = TrouverEcran("Connexion"),
            ["mot-de-passe-oublie"] = TrouverEcran("Mot de passe oublié"),
            // Tâche 10 (licence d'appareil) : voir le commentaire de "Poste bloqué" dans
            // Ecrans ci-dessus — même raison de ne pas être une clé de sidebar que
            // "premiere-connexion" ci-dessus.
            ["appareil-bloque"] = TrouverEcran("Poste bloqué"),
            // Suspension d'établissement : voir le commentaire de "Établissement
            // suspendu" dans Ecrans ci-dessus — même raison de ne pas être une clé de
            // sidebar que "appareil-bloque" ci-dessus.
            ["etablissement-suspendu"] = TrouverEcran("Établissement suspendu"),
            // "Se déconnecter" du badge du pied de sidebar (Controls/AppShell,
            // RAPPORT.md) : ramène au même écran "Connexion" que le démarrage
            // de l'application, après qu'AppShell a lui-même vidé
            // SessionUtilisateur et le cache de session persistée.
            ["deconnexion"] = TrouverEcran("Connexion"),
        };

        ServiceModal.Instance.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ServiceModal.ModalActif))
                OnPropertyChanged(nameof(ModalActif));
        };

        // Démarrage toujours sur Connexion (jamais Ecrans[0]/Galerie de
        // tokens) — en Debug comme en Release : c'est le seul point d'entrée
        // réel de l'appli. Seule exception (2026-10-28) : un poste tout juste
        // installé, pas encore rattaché à son école, commence par le rattachement.
        EcranSelectionne = TrouverEcran(PosteEstRattache() ? "Connexion" : "Rattachement du poste");
    }

    private EntreeEcran TrouverEcran(string nom) => Ecrans.First(e => e.Nom == nom);

    /// <summary>Vrai si le poste connaît son école. Une configuration illisible garde l'ancien comportement (écran de connexion, qui dit
    /// lui-même ce qui manque) plutôt que d'envoyer vers le rattachement un poste dont l'adresse du serveur est inconnue.</summary>
    private static bool PosteEstRattache()
    {
        try
        {
            return ConfigurationClient.Actuelle.EstRattache;
        }
        catch (Exception e) when (e is System.IO.IOException or System.IO.InvalidDataException or System.Text.Json.JsonException)
        {
            return true;
        }
    }

    partial void OnEcranSelectionneChanged(EntreeEcran? value)
    {
        if (value is not null) ChronoPerformance.MesurerEcran(value.Nom);
        // Écrans ouverts sans passer par NaviguerAsync (après connexion, par exemple) : leur clé sert de point de départ.
        if (value is not null && _ecranParCleNav.FirstOrDefault(p => ReferenceEquals(p.Value, value) && ClesHistorique.Contains(p.Key)).Key is { } cle) _cleCourante = cle;
        EcranActuel = value?.Fabrique();
    }

    /// <summary>Abonnement au point d'extension NavigationDemandee
    /// (Controls/AppShell.cs) : c'est ici, et seulement ici, que ce projet
    /// décide enfin ce qu'un clic de sidebar signifie — AppShell lui-même ne
    /// route jamais rien (voir son commentaire de tête). Se désabonne de
    /// l'AppShell précédent avant de s'abonner au nouveau, pour ne jamais
    /// accumuler de gestionnaires sur des instances devenues inutilisées
    /// (chaque écran de Ecrans construit une AppShell fraîche à chaque
    /// sélection, jamais réutilisée).</summary>
    partial void OnEcranActuelChanged(object? value)
    {
        if (_appShellAbonne is not null)
        {
            _appShellAbonne.NavigationDemandee -= SurNavigationDemandee;
            _appShellAbonne.RechercheDemandee -= SurRechercheDemandee;
            _appShellAbonne.RetourDemande -= SurRetourDemande;
        }

        _appShellAbonne = value as AppShell;

        if (_appShellAbonne is not null)
        {
            _appShellAbonne.NavigationDemandee += SurNavigationDemandee;
            _appShellAbonne.RechercheDemandee += SurRechercheDemandee;
            _appShellAbonne.RetourDemande += SurRetourDemande;
            _appShellAbonne.PeutRevenir = PeutRevenir;
        }
        else
        {
            // Connexion, verrouillage, blocage : une nouvelle session repart sans historique.
            _historique.Clear();
            _cleCourante = null;
        }

        if (_connexionAbonnee is not null)
        {
            _connexionAbonnee.ConnexionReussie -= SurConnexionReussie;
        }

        if (_connexionAbonnee is not null)
        {
            _connexionAbonnee.EtablissementSuspendu -= SurEtablissementSuspendu;
        }

        if (_connexionAbonnee is not null)
        {
            _connexionAbonnee.MotDePasseOublieDemande -= SurMotDePasseOublieDemande;
        }

        _connexionAbonnee = (value as ConnexionView)?.DataContext as ConnexionViewModel;

        if (_connexionAbonnee is not null)
        {
            _connexionAbonnee.ConnexionReussie += SurConnexionReussie;
        }

        if (_connexionAbonnee is not null)
        {
            _connexionAbonnee.EtablissementSuspendu += SurEtablissementSuspendu;
        }

        if (_connexionAbonnee is not null)
        {
            _connexionAbonnee.MotDePasseOublieDemande += SurMotDePasseOublieDemande;
        }

        if (_motDePasseOublieAbonne is not null)
        {
            _motDePasseOublieAbonne.RetourConnexionDemande -= SurRetourConnexionDemande;
        }

        _motDePasseOublieAbonne = (value as MotDePasseOublieView)?.DataContext as MotDePasseOublieViewModel;

        if (_motDePasseOublieAbonne is not null)
        {
            _motDePasseOublieAbonne.RetourConnexionDemande += SurRetourConnexionDemande;
        }

        if (_rattachementAbonne is not null)
        {
            _rattachementAbonne.PosteRattache -= SurRetourConnexionDemande;
        }

        _rattachementAbonne = (value as RattachementPosteView)?.DataContext as RattachementPosteViewModel;

        if (_rattachementAbonne is not null)
        {
            _rattachementAbonne.PosteRattache += SurRetourConnexionDemande;
        }

        if (_premiereConnexionAbonnee is not null)
        {
            _premiereConnexionAbonnee.MotDePasseDefini -= SurMotDePasseDefini;
        }

        _premiereConnexionAbonnee = (value as PremiereConnexionView)?.DataContext as PremiereConnexionViewModel;

        if (_premiereConnexionAbonnee is not null)
        {
            _premiereConnexionAbonnee.MotDePasseDefini += SurMotDePasseDefini;
        }

        if (_conditionsAbonnees is not null)
        {
            _conditionsAbonnees.ConditionsAcceptees -= SurConditionsAcceptees;
            _conditionsAbonnees.ConditionsRefusees -= SurConditionsRefusees;
        }

        _conditionsAbonnees = (value as ConditionsUtilisationView)?.DataContext as ConditionsUtilisationViewModel;

        if (_conditionsAbonnees is not null)
        {
            _conditionsAbonnees.ConditionsAcceptees += SurConditionsAcceptees;
            _conditionsAbonnees.ConditionsRefusees += SurConditionsRefusees;
        }

        if (_contenuAbonne is not null)
        {
            _contenuAbonne.NavigationDemandee -= SurNavigationDemandee;
        }

        // Repli sur value lui-même (pas seulement AppShell.Content) : les
        // Portails Élève/Parent (Controls/PortalShell, PAS un AppShell) sont
        // posés directement comme EcranActuel (voir Ecrans, "Portail élève"/
        // "Portail parent") — leur DataContext (PortailEleveViewModel/
        // PortailParentViewModel) implémente IDemandeNavigation pour
        // RetourFicheCommand sans jamais passer par un AppShell.Content.
        _contenuAbonne = (((value as AppShell)?.Content as Control) ?? value as Control)?.DataContext as IDemandeNavigation;

        if (_contenuAbonne is not null)
        {
            _contenuAbonne.NavigationDemandee += SurNavigationDemandee;
        }
    }

    /// <summary>Une connexion réussie ramène toujours au tableau de bord —
    /// même entrée du catalogue que le nav-item "tableau-de-bord"
    /// (_ecranParCleNav), pas une AppShell construite à la main ici : une
    /// seule source de vérité pour "l'écran canonique de cette section".</summary>
    // Résolu via le conteneur DI (RAPPORT.md §78), plus un `new(...)` direct :
    // AppShell doit pouvoir résoudre la MÊME instance pour exposer
    // "Synchroniser maintenant" au pied de sidebar — voir le commentaire sur
    // son enregistrement dans EnregistrementServices.
    private readonly ServiceSynchronisationArrierePlan _synchronisationArrierePlan =
        ConteneurApplication.Fournisseur.GetRequiredService<ServiceSynchronisationArrierePlan>();

    private void SurConnexionReussie(object? sender, EventArgs e)
    {
        // Tâche 10 (licence d'appareil) : vérifié EN PREMIER, avant même de démarrer la
        // synchro en arrière-plan — un poste bloqué ne doit ni pousser ni tirer de données
        // (voir docs/superpowers/specs/2026-10-12-licence-appareil-design.md).
        if (_connexionAbonnee?.EstAppareilBloque == true)
        {
            EcranSelectionne = _ecranParCleNav["appareil-bloque"];
            return;
        }

        _synchronisationArrierePlan.Demarrer();
        _ = ReprendrePhotosAsync();

        if (SessionUtilisateur.DoitChangerMotDePasse)
        {
            ContextePremiereConnexion.MotDePasseActuel = _connexionAbonnee?.MotDePasse;
            EcranSelectionne = _ecranParCleNav["premiere-connexion"];
            return;
        }

        _ = AllerApresConnexionAsync();
    }

    /// <summary>Photos laissées en clair dans le dossier « photos » (avant RAPPORT.md §127.6, lot 5) : reprises dans la base chiffrée, puis effacées.
    /// En arrière-plan et sans message : un échec laisse les fichiers en place, repris à la connexion suivante.</summary>
    private static async Task ReprendrePhotosAsync()
    {
        try
        {
            if (ConteneurApplication.Fournisseur.GetService<IServicePhotoEleve>() is { } photos)
                await photos.ReprendreFichiersAsync(CancellationToken.None);
        }
        catch (Exception)
        {
        }
    }

    private readonly IServiceConditionsUtilisation _conditionsUtilisation =
        ConteneurApplication.Fournisseur.GetService<IServiceConditionsUtilisation>() ?? new ServiceConditionsUtilisationLocal();

    /// <summary>Conditions d'utilisation d'abord, tant que la version en vigueur n'est pas acceptée ; sinon le tableau de bord.</summary>
    private async Task AllerApresConnexionAsync()
    {
        var cle = await AiguillageApresConnexion.CleEcranAsync(_conditionsUtilisation);
        if (cle == "tableau-de-bord") await AllerAuTableauDeBordAsync();
        else EcranSelectionne = _ecranParCleNav[cle];
    }

    private void SurConditionsAcceptees(object? sender, EventArgs e) => _ = AllerAuTableauDeBordAsync();

    /// <summary>Le tableau de bord de l'école, ou celui de l'enseignant connecté (RAPPORT.md §145).</summary>
    private async Task AllerAuTableauDeBordAsync()
    {
        if (SessionUtilisateur.EstEnseignant && await PreparerEcranEnseignantAsync("enseignants-tableau-de-bord"))
        {
            EcranSelectionne = _ecranParCleNav["enseignants-tableau-de-bord"];
            return;
        }

        EcranSelectionne = _ecranParCleNav["tableau-de-bord"];
    }

    /// <summary>Pose la fiche de l'enseignant connecté comme contexte de son tableau de bord ou de son emploi du temps : jamais celle d'un
    /// autre, quel que soit le chemin suivi. Faux (navigation abandonnée) si la fiche est introuvable.</summary>
    private static async Task<bool> PreparerEcranEnseignantAsync(string cle)
    {
        if (cle is not ("enseignants-tableau-de-bord" or "enseignants-emploi-du-temps")) return true;

        try
        {
            var perimetre = await PerimetreSession.ObtenirAsync(CancellationToken.None);
            if (perimetre?.EnseignantId is not { } enseignantId) return false;
            // Le dépôt du domaine n'est pas dans le conteneur : on le construit sur la base locale, comme ServiceEnseignantsLocal.
            await using var contexte = GenieSoft.Client.Data.GenieSoftLocalDbContext.OuvrirBaseParDefaut();
            var moi = await new GenieSoft.Client.Data.LocalEnseignantRepository(contexte)
                .ObtenirParIdAsync(enseignantId, ConfigurationClient.Actuelle.EtablissementId, CancellationToken.None);
            if (moi is null) return false;

            if (cle == "enseignants-emploi-du-temps") ContexteEmploiDuTempsEnseignant.Prochain = (moi.Id, $"{moi.Prenom} {moi.Nom}");
            else ContexteTableauDeBordEnseignant.Prochain = new ViewModels.Enseignants.EnseignantLigne(
                moi.Id, moi.Prenom, moi.Nom, moi.StatutEnseignantId, moi.Actif, moi.CodeEnseignant, moi.Sexe, moi.Telephone,
                moi.Qualification, moi.Specialite, moi.Email);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>Refuser les conditions, c'est renoncer à utiliser le logiciel : même nettoyage qu'une déconnexion (session mémorisée
    /// comprise), puis retour à l'écran de connexion. Même sortie pour « Retour à la connexion » des écrans de blocage : la session
    /// mémorisée effacée, le nouvel écran de connexion ne rouvre pas tout seul le blocage.</summary>
    private void SurConditionsRefusees(object? sender, EventArgs e)
    {
        ServiceDeconnexion.Nettoyer();
        EcranSelectionne = _ecranParCleNav["connexion"];
    }

    /// <summary>Levé depuis ConnexionViewModel.SeConnecter lui-même (avant toute connexion
    /// réussie, contrairement à SurConnexionReussie ci-dessus) quand l'Api refuse la
    /// connexion parce que l'établissement est suspendu — voir
    /// docs/superpowers/specs/2026-10-13-suspension-etablissement-design.md.</summary>
    private void SurMotDePasseOublieDemande(object? sender, EventArgs e) => EcranSelectionne = _ecranParCleNav["mot-de-passe-oublie"];

    private void SurRetourConnexionDemande(object? sender, EventArgs e) => EcranSelectionne = _ecranParCleNav["connexion"];

    private void SurEtablissementSuspendu(object? sender, EventArgs e)
    {
        EcranSelectionne = _ecranParCleNav["etablissement-suspendu"];
    }

    /// <summary>Le mot de passe vient d'être défini avec succès : passe aux
    /// conditions d'utilisation si elles restent à accepter, sinon au tableau
    /// de bord (la synchro tourne déjà depuis SurConnexionReussie).</summary>
    private void SurMotDePasseDefini(object? sender, EventArgs e) => _ = AllerApresConnexionAsync();

    /// <summary>Un clic de nav-item ramène TOUJOURS à la racine de sa
    /// section (jamais une pile d'historique/retour arrière) : même en
    /// pleine "Fiche élève", cliquer "Élèves" reconstruit l'écran de liste à
    /// neuf. Une clé sans entrée canonique (ne devrait jamais arriver tant
    /// que les 13 clés de GroupesParDefaut restent synchronisées avec ce
    /// dictionnaire) est ignorée silencieusement plutôt que de lever une
    /// exception sur un simple clic utilisateur.</summary>
    private void SurNavigationDemandee(object? sender, string cle) => _ = NaviguerAsync(cle);

    /// <summary>Écrans du menu : les seuls gardés dans l'historique de la flèche ←. Une fiche lit son contexte une seule fois
    /// à l'ouverture : la rouvrir depuis l'historique montrerait une fiche vide ou celle d'un autre élève.</summary>
    private static readonly HashSet<string> ClesHistorique =
    [
        "tableau-de-bord", "eleves", "enseignants", "classes", "emploi-du-temps", "stages", "matieres", "notes", "presences",
        "examens", "finances", "documents", "statistiques", "utilisateurs", "parametres", "anomalies-synchronisation",
    ];

    private const int TailleHistorique = 20;
    private readonly List<string> _historique = [];
    private string? _cleCourante;

    public bool PeutRevenir => _historique.Count > 0;

    private void SurRetourDemande(object? sender, EventArgs e) => _ = RevenirAsync();

    /// <summary>Flèche ← et Alt+← : l'écran du menu précédent, en passant par l'alerte « modifications non enregistrées ».</summary>
    [RelayCommand]
    private async Task RevenirAsync()
    {
        while (_historique.Count > 0)
        {
            var cle = _historique[^1];
            _historique.RemoveAt(_historique.Count - 1);
            if (cle == _cleCourante) continue;
            if (!await NaviguerAsync(cle, memoriser: false)) _historique.Add(cle); // l'utilisateur est resté : rien n'est perdu
            return;
        }
    }

    /// <summary>Navigue vers <paramref name="cle"/>, sauf si l'écran affiché porte des modifications non enregistrées
    /// (<see cref="IChangementsNonEnregistres"/>) que l'utilisateur choisit de conserver (RAPPORT.md §93, F5).
    /// SANS modification en attente, aucune attente n'a lieu : la méthode va jusqu'au bout de façon synchrone, donc
    /// <see cref="EcranSelectionne"/> est déjà à jour quand l'événement de navigation rend la main.</summary>
    private async Task<bool> NaviguerAsync(string cle, bool memoriser = true)
    {
        // Compte Enseignant (RAPPORT.md §145) : uniquement ses écrans, et son propre tableau de bord ou emploi du temps.
        if (SessionUtilisateur.EstEnseignant)
        {
            cle = AccesEcransEnseignant.Rediriger(cle);
            if (!AccesEcransEnseignant.EstAutorisee(cle) || !await PreparerEcranEnseignantAsync(cle))
            {
                return false;
            }
        }
        else if (!AccesEcrans.EstAutorisee(cle))
        {
            // Lien ancien, recherche ou raccourci vers un écran hors des droits (RAPPORT.md §148) : un message clair, jamais l'écran.
            await ServiceModal.Instance.ConfirmerAsync("Accès non autorisé", AccesEcrans.MessageRefus, _ => Task.CompletedTask, "Compris", "Fermer");
            return false;
        }

        if (!_ecranParCleNav.TryGetValue(cle, out var entree))
        {
            return false;
        }

        if (!await GardeChangementsNonEnregistres.PeutQuitterAsync(_contenuAbonne, ServiceModal.Instance))
        {
            return false;
        }

        if (memoriser && _cleCourante is { } precedente && precedente != cle && ClesHistorique.Contains(precedente))
        {
            _historique.Add(precedente);
            if (_historique.Count > TailleHistorique) _historique.RemoveAt(0);
        }

        _cleCourante = cle;
        EcranSelectionne = entree;
        return true;
    }

    /// <summary>Déclenché par le clic sur le bouton "sidebar-search" de l'AppShell affichée
    /// (RAPPORT.md §91) — fire-and-forget classique, même convention que tout gestionnaire
    /// d'événement de ce fichier qui enchaîne sur une opération asynchrone.</summary>
    private void SurRechercheDemandee(object? sender, EventArgs e) => _ = OuvrirRechercheAsync();

    /// <summary>Palette de recherche globale (élèves/enseignants/classes/écrans, RAPPORT.md §91) —
    /// même méthode pour les deux déclencheurs possibles : le clic sur le bouton de la sidebar
    /// (via <see cref="SurRechercheDemandee"/>) ET le raccourci clavier global Ctrl/Cmd+K
    /// (MainWindow.axaml, lié directement à <see cref="OuvrirRechercheCommand"/> puisqu'aucune
    /// AppShell n'est assez stable entre deux navigations pour porter elle-même ce raccourci — une
    /// nouvelle instance est reconstruite à chaque écran, voir OnEcranSelectionneChanged). Les 3
    /// dépôts sont résolus par DI vers leurs implémentations locales SQLite (EnregistrementServices),
    /// jamais HTTP — respecte l'architecture hors-ligne même ici.
    ///
    /// Bascule (signalement utilisateur, RAPPORT.md §91) : re-déclencher ce même geste (re-cliquer
    /// la sidebar, re-appuyer Ctrl/Cmd+K) pendant que la palette est déjà ouverte la REFERMAIT sans
    /// rien faire d'autre (catch InvalidOperationException ci-dessous, silencieux) — perçu comme
    /// "la fermeture ne fonctionne pas" par quiconque attend qu'un bouton bascule ouvre/ferme, comme
    /// n'importe quel menu de cette sidebar. Désormais, si la palette est déjà la modale active, ce
    /// même geste la ferme (comme Échap) au lieu d'échouer silencieusement.</summary>
    [RelayCommand]
    private async Task OuvrirRechercheAsync()
    {
        if (Verrouillage is not null) return;   // Ctrl+K est posé sur la fenêtre : il agit aussi derrière le verrou

        if (ServiceModal.Instance.ModalActif is RecherchePaletteViewModel dejaOuverte)
        {
            dejaOuverte.AnnulerCommand.Execute(null);
            return;
        }

        try
        {
            var cle = await ServiceModal.Instance.OuvrirAsync(new RecherchePaletteViewModel(
                ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(),
                ConteneurApplication.Fournisseur.GetRequiredService<IEnseignantRepository>(),
                ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>()));

            if (cle is not null)
            {
                SurNavigationDemandee(this, cle);
            }
        }
        catch (InvalidOperationException)
        {
            // Une autre modal (pas la palette elle-même, déjà traitée ci-dessus) est déjà active
            // (ex. confirmation de déconnexion déclenchée juste avant) : rien à faire, l'utilisateur
            // voit déjà cette modal-là — pas une vraie erreur.
        }
    }
}
