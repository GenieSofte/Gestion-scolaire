using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using GenieSoft.Client.ViewModels.Modals;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Enseignants;

/// <summary>
/// Alimente EnseignantsFicheView : la Fiche Enseignant (RAPPORT.md §107 audit, §108 implémentation).
///
/// Refonte du 2026-10-16 — ce qui était FICTIF est désormais lu en base, PAR ENSEIGNANT : la date de naissance « 14 juin 1989 », l'adresse « Quartier Kalley », l'historique « 2026–2027 / Recrutement »,
/// les « Alertes » toujours vides et l'identité de repli « Zeinabou Moussa » ont disparu (l'enseignant n'a ni date de naissance ni adresse : ces champs reviendront avec leur vraie donnée, Phase 2).
/// Les champs réels jamais montrés (code, sexe, email, statut, matières enseignées) sont affichés.
///
/// Principes (les mêmes que la Fiche Élève, §106) : chaque section se charge, se vide ou échoue INDÉPENDAMMENT (<see cref="SectionFiche{T}"/>) — jamais de « Aucune classe » pour une panne ;
/// aucun message technique ; un message de succès ET d'échec pour chaque action ; l'identité est RELUE en base à l'ouverture et après chaque changement (la fiche restait figée sur l'ancienne
/// identité après « Modifier », et une seconde modification pouvait écraser la première) ; la CONSULTATION est ouverte à tout utilisateur connecté, seules les ACTIONS sont gardées par leur
/// permission ; en dessous d'une largeur, la mise en page se compacte (<see cref="EstCompact"/>, posé par le code-behind).
///
/// Les documents sont le seul service en ligne seulement : leur section dit clairement quand le serveur est injoignable (jamais « Aucun document »).
/// </summary>
public sealed partial class EnseignantsFicheViewModel : ViewModelBase, IDemandeNavigation
{
    /// <summary>Délai laissé au serveur pour lister les documents (un serveur qui ne répond pas ne doit pas bloquer la fiche).</summary>
    private static readonly TimeSpan DelaiLectureDocuments = TimeSpan.FromSeconds(20);

    /// <summary>Délai laissé au serveur pour recevoir un fichier (jusqu'à 10 Mo).</summary>
    private static readonly TimeSpan DelaiEnvoiDocument = TimeSpan.FromSeconds(90);

    private readonly IServiceFicheEnseignant _fiche;
    private readonly IEnseignantRepository _enseignants;
    private readonly IStatutEnseignantRepository _statuts;
    private readonly IMatiereRepository _matieres;
    private readonly IDocumentEnseignantRepository _documents;
    private readonly ChangementStatutEnseignant _changementStatut;
    private readonly Func<DateTime> _maintenant;
    private readonly ISalairesRepository? _salaires;

    private EnseignantLigne? _enseignant;
    private IdentiteEnseignant? _identite;

    // ---------- Identité ----------

    [ObservableProperty]
    public partial string NomAffiche { get; set; }

    [ObservableProperty]
    public partial string InitialesAffichees { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatutAffiche))]
    public partial bool ActifAffiche { get; set; }

    /// <summary>« Actif » ou « Archivé » : le même vocabulaire que la Fiche Élève (« Désactivé » et sa corbeille sont abandonnés).</summary>
    public string StatutAffiche => ActifAffiche ? "Actif" : "Archivé";

    [ObservableProperty]
    public partial string CodeAffiche { get; set; }

    /// <summary>Statut contractuel (« Permanent », « Vacataire »…), à ne pas confondre avec <see cref="StatutAffiche"/> (dossier actif ou archivé).</summary>
    [ObservableProperty]
    public partial string ContratAffiche { get; set; }

    [ObservableProperty]
    public partial string SexeAffiche { get; set; }

    [ObservableProperty]
    public partial string TelephoneAffiche { get; set; }

    [ObservableProperty]
    public partial string EmailAffiche { get; set; }

    [ObservableProperty]
    public partial string QualificationAffichee { get; set; }

    [ObservableProperty]
    public partial string SpecialiteAffichee { get; set; }

    [ObservableProperty]
    public partial string NumeroCarteIdentiteAffiche { get; set; }

    [ObservableProperty]
    public partial string ExperienceAffichee { get; set; }

    [ObservableProperty]
    public partial string DossierCreeLe { get; set; }

    /// <summary>« ENS-0042 · Mathématiques » sous le nom : le code et la spécialité quand ils existent.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AUnResumeEntete))]
    public partial string ResumeEntete { get; set; }

    public bool AUnResumeEntete => !string.IsNullOrWhiteSpace(ResumeEntete);

    [ObservableProperty]
    public partial bool TelephoneRenseigne { get; set; }

    [ObservableProperty]
    public partial bool EmailRenseigne { get; set; }

    [ObservableProperty]
    public partial bool CodeRenseigne { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<BreadcrumbItem> FilAriane { get; set; }

    // ---------- État global ----------

    /// <summary>Vrai pendant la lecture initiale de l'identité et des sections locales.</summary>
    [ObservableProperty]
    public partial bool EstChargement { get; set; } = true;

    /// <summary>Message quand la fiche elle-même ne peut pas s'afficher (aucun enseignant, dossier introuvable, session fermée, lecture impossible).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AErreurIdentite))]
    [NotifyPropertyChangedFor(nameof(FicheAffichable))]
    public partial string? ErreurIdentite { get; set; }

    public bool AErreurIdentite => ErreurIdentite is not null;

    public bool FicheAffichable => ErreurIdentite is null;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstLarge))]
    public partial bool EstCompact { get; set; }

    public bool EstLarge => !EstCompact;

    /// <summary>Confirmation de la dernière action réussie (« Le dossier de X a été mis à jour. »), effacée à l'action suivante.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AConfirmation))]
    public partial string? MessageConfirmation { get; set; }

    /// <summary>Échec de la dernière action, en français, sans détail technique.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AUnEchec))]
    public partial string? MessageEchec { get; set; }

    // Chaque message part aussi en notification flottante (RAPPORT §204) ; les propriétés restent pour les tests.
    partial void OnMessageConfirmationChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Succes(value); }
    partial void OnMessageEchecChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Echec(value); }

    public bool AConfirmation => MessageConfirmation is not null;

    public bool AUnEchec => MessageEchec is not null;

    [ObservableProperty]
    public partial int OngletIndex { get; set; }

    /// <summary>Vrai pendant l'envoi d'un document au serveur.</summary>
    [ObservableProperty]
    public partial bool EstEnCoursDepot { get; set; }

    // ---------- Droits (les ACTIONS seulement : la consultation est ouverte à tous les rôles) ----------

    public bool PeutModifier { get; } = GardeDroits.Autorise(CodesPermission.EnseignantModifier);

    /// <summary>Même règle que le serveur : seuls les comptes qui créent ou modifient un enseignant reçoivent son numéro de carte d'identité.</summary>
    public bool VoitNumeroCarteIdentite { get; } = GardeDroits.AutoriseUnDe(CodesPermission.EnseignantCreer, CodesPermission.EnseignantModifier);

    // ---------- Rémunération (spec 2026-11-03) : salaire prévu, réservé à qui consulte les dépenses ----------

    public bool VoitRemuneration { get; }

    public bool PeutDefinirRemuneration { get; }

    private RemunerationApiDto? _remuneration;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LibelleBoutonRemuneration))]
    public partial string RemunerationAffichee { get; set; } = PresentationFicheEnseignant.Remuneration(null);

    public string LibelleBoutonRemuneration => _remuneration is null ? "Définir" : "Modifier";

    [ObservableProperty]
    public partial string? ErreurRemuneration { get; set; }

    private async Task ChargerRemunerationAsync()
    {
        if (!VoitRemuneration || _salaires is null || _enseignant is null) return;
        try
        {
            _remuneration = await _salaires.ObtenirRemunerationAsync(IdEnseignant, CancellationToken.None);
            ErreurRemuneration = null;
        }
        catch (Exception)
        {
            _remuneration = null;
            ErreurRemuneration = "Le salaire prévu n'a pas pu être chargé.";
        }

        RemunerationAffichee = PresentationFicheEnseignant.Remuneration(_remuneration);
        OnPropertyChanged(nameof(LibelleBoutonRemuneration));
    }

    [RelayCommand]
    private async Task DefinirRemunerationAsync()
    {
        if (!PeutDefinirRemuneration || _salaires is null || _enseignant is null) return;
        var vm = new Modals.DefinirRemunerationViewModel(IdEnseignant, NomAffiche, _remuneration, _salaires);
        if (await ServiceModal.Instance.OuvrirAsync(vm) == true) await ChargerRemunerationAsync();
    }
    // Sections selon les droits (RAPPORT.md §148) : le Comptable ne voit que l'identité, les matières, l'historique et le statut.
    public bool VoitEmploiDuTemps { get; } = GardeDroits.Autorise(CodesPermission.CreneauEdtConsulter);
    public bool VoitClasses { get; } = GardeDroits.Autorise(CodesPermission.AffectationEnseignantConsulter);
    public bool PeutChangerStatut { get; } = GardeDroits.Autorise(CodesPermission.EnseignantDesactiver);
    public bool PeutDeposerDocument { get; } = GardeDroits.Autorise(CodesPermission.DocumentEnseignantCreer);

    /// <summary>Le CONTENU d'un document (diplôme, contrat de travail) est réservé aux rôles qui ont le droit de le consulter : un contrat peut mentionner un salaire.</summary>
    public bool PeutTelechargerDocument { get; } = GardeDroits.Autorise(CodesPermission.DocumentEnseignantConsulter);

    // ---------- Sections ----------

    public SectionFiche<IReadOnlyList<string>> Matieres { get; }
    public SectionFiche<ClassesAffichage> Classes { get; }
    public SectionFiche<PlanningAffichage> Planning { get; }
    public SectionFiche<IReadOnlyList<AlerteFiche>> Alertes { get; }
    public SectionFiche<DocumentsAffichage> Documents { get; }

    /// <summary>Lecture initiale (identité, puis sections) : les tests l'attendent ; l'écran la lance à la construction.</summary>
    public Task ChargementInitial { get; }

    public EnseignantsFicheViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IServiceFicheEnseignant>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IEnseignantRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IStatutEnseignantRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IMatiereRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IDocumentEnseignantRepository>(),
               salaires: ConteneurApplication.Fournisseur.GetRequiredService<ISalairesRepository>())
    {
    }

    public EnseignantsFicheViewModel(
        IServiceFicheEnseignant fiche, IEnseignantRepository enseignants, IStatutEnseignantRepository statuts,
        IMatiereRepository matieres, IDocumentEnseignantRepository documents, Func<DateTime>? maintenant = null,
        ISalairesRepository? salaires = null)
    {
        _fiche = fiche;
        _enseignants = enseignants;
        _statuts = statuts;
        _matieres = matieres;
        _documents = documents;
        _maintenant = maintenant ?? (() => DateTime.Now);
        _salaires = salaires;
        VoitRemuneration = salaires is not null && GardeDroits.Autorise(CodesPermission.DepenseConsulter);
        PeutDefinirRemuneration = VoitRemuneration && GardeDroits.Autorise(CodesPermission.DepenseCreer);
        _changementStatut = new ChangementStatutEnseignant(enseignants, fiche, () => _maintenant().Date);

        _enseignant = ContexteFicheEnseignant.Prochain;
        ContexteFicheEnseignant.Prochain = null;

        // Sans enseignant transmis, la fiche n'invente RIEN : libellés neutres, puis un message clair (ErreurIdentite).
        NomAffiche = _enseignant?.Nom ?? "Enseignant";
        InitialesAffichees = _enseignant?.Initiales ?? "?";
        ActifAffiche = _enseignant?.Actif ?? true;
        CodeAffiche = PresentationFicheEnseignant.Valeur(_enseignant?.CodeEnseignant);
        ContratAffiche = PresentationFicheEnseignant.NonRenseigne;
        SexeAffiche = PresentationFicheEnseignant.Valeur(_enseignant?.Sexe);
        TelephoneAffiche = PresentationFicheEnseignant.Valeur(_enseignant?.Telephone);
        EmailAffiche = PresentationFicheEnseignant.Valeur(_enseignant?.Email);
        QualificationAffichee = PresentationFicheEnseignant.Valeur(_enseignant?.Qualification);
        SpecialiteAffichee = PresentationFicheEnseignant.Valeur(_enseignant?.Specialite);
        NumeroCarteIdentiteAffiche = PresentationFicheEnseignant.Valeur(_enseignant?.NumeroCarteIdentite);
        ExperienceAffichee = PresentationFicheEnseignant.Experience(_enseignant?.AnneesExperience);
        DossierCreeLe = string.Empty;
        ResumeEntete = string.Empty;
        TelephoneRenseigne = PresentationFicheEnseignant.EstRenseigne(_enseignant?.Telephone);
        EmailRenseigne = PresentationFicheEnseignant.EstRenseigne(_enseignant?.Email);
        CodeRenseigne = PresentationFicheEnseignant.EstRenseigne(_enseignant?.CodeEnseignant);
        FilAriane = ConstruireFilAriane();

        Matieres = new(
            async ct =>
            {
                var matieres = await _fiche.ObtenirMatieresEnseigneesAsync(IdEnseignant, ct);
                return (IReadOnlyList<string>)matieres.Select(m => m.Nom).ToList();
            },
            () => "Aucune matière enseignée n'est déclarée pour cet enseignant. Utilisez « Modifier » pour en ajouter.",
            () => $"Les matières de {NomAffiche} n'ont pas pu être chargées.",
            l => l.Count == 0);

        Classes = new(
            async ct =>
            {
                var annees = await _fiche.ObtenirAnneesAsync(ct);
                var affectations = await _fiche.ObtenirAffectationsAsync(IdEnseignant, null, ct);
                return PresentationFicheEnseignant.Classes(affectations, annees, _maintenant());
            },
            () => "Aucune affectation enregistrée pour cet enseignant.",
            () => $"Les classes de {NomAffiche} n'ont pas pu être chargées.",
            c => !c.ALignes && !c.AUnHistorique);

        Planning = new(
            async ct =>
            {
                var annees = await _fiche.ObtenirAnneesAsync(ct);
                var courante = PresentationFicheEnseignant.AnneeEnCours(annees, _maintenant());
                // Sans année en cours, AUCUN créneau (jamais « toutes les années » : Guid.Empty n'en désigne aucune).
                var creneaux = await _fiche.ObtenirCreneauxAsync(IdEnseignant, courante?.Id ?? Guid.Empty, ct);
                return PresentationFicheEnseignant.Planning(creneaux, _maintenant());
            },
            () => "L'emploi du temps n'est pas disponible.",
            () => $"L'emploi du temps de {NomAffiche} n'a pas pu être chargé.");

        Documents = new(
            async ct =>
            {
                using var delai = CancellationTokenSource.CreateLinkedTokenSource(ct);
                delai.CancelAfter(DelaiLectureDocuments);
                var documents = await _documents.ObtenirDocumentsAsync(IdEnseignant, delai.Token);
                return PresentationFicheEnseignant.Documents(documents);
            },
            () => "Aucun type de document n'est prévu pour cet enseignant.",
            () => $"Les documents de {NomAffiche} sont conservés sur le serveur et ne peuvent pas être lus pour l'instant : vérifiez la connexion de ce poste, puis réessayez.",
            d => d.Cartes.Count == 0);

        Alertes = new(
            async ct =>
            {
                var identite = _identite;
                if (identite is null)
                {
                    return [];
                }

                var annees = await _fiche.ObtenirAnneesAsync(ct);
                var courante = PresentationFicheEnseignant.AnneeEnCours(annees, _maintenant());
                var signaux = await _fiche.ObtenirSignauxAsync(IdEnseignant, [courante?.Id ?? Guid.Empty], _maintenant(), ct);
                return PresentationFicheEnseignant.Alertes(identite, Classes.Donnees, Documents.Donnees, signaux);
            },
            () => "Aucune alerte : tout est en ordre pour cet enseignant.",
            () => $"Les alertes de {NomAffiche} n'ont pas pu être calculées.",
            a => a.Count == 0);

        ChargementInitial = ChargerAsync();
    }

    private Guid IdEnseignant => _enseignant?.Id ?? Guid.Empty;

    private IReadOnlyList<BreadcrumbItem> ConstruireFilAriane() => [new("Enseignants", false), new(NomAffiche, true)];

    // ====================================================================================================
    // Chargement
    // ====================================================================================================

    private async Task ChargerAsync()
    {
        EstChargement = true;
        ErreurIdentite = null;

        try
        {
            if (_enseignant is null)
            {
                ErreurIdentite = "Aucun enseignant n'est sélectionné. Ouvrez une fiche depuis la liste des enseignants.";
                return;
            }

            if (!SessionUtilisateur.EstConnecte)
            {
                ErreurIdentite = "Votre session n'est plus ouverte. Reconnectez-vous pour consulter ce dossier.";
                return;
            }

            if (!await RelireIdentiteAsync())
            {
                return;
            }

            // Sections locales : chacune attrape ses propres erreurs, aucune n'empêche les autres.
            await Task.WhenAll(Matieres.ChargerAsync(), Classes.ChargerAsync(), Planning.ChargerAsync(), ChargerRemunerationAsync());
            await Alertes.ChargerAsync();
        }
        finally
        {
            EstChargement = false;
        }

        // Les documents viennent du serveur : la fiche est déjà utilisable pendant cette lecture, puis les alertes sont recalculées avec ce qu'on y a trouvé.
        if (ErreurIdentite is null && _enseignant is not null)
        {
            await Documents.ChargerAsync();
            await Alertes.ChargerAsync();
        }
    }

    /// <summary>Relit l'identité en base et remplace <c>_enseignant</c> (défaut C1 du §107 : la fiche restait figée et une seconde modification écrasait la première). Faux (avec <see cref="ErreurIdentite"/>) si le dossier ne peut pas s'afficher.</summary>
    private async Task<bool> RelireIdentiteAsync()
    {
        IdentiteEnseignant? identite;
        try
        {
            identite = await _fiche.ObtenirIdentiteAsync(IdEnseignant, CancellationToken.None);
        }
        catch (Exception)
        {
            ErreurIdentite = $"Le dossier de {NomAffiche} n'a pas pu être lu. Réessayez dans un instant ; vos données restent en sécurité sur ce poste.";
            return false;
        }

        if (identite is null)
        {
            ErreurIdentite = "Ce dossier est introuvable. Il a peut-être été supprimé, ou il n'est pas encore arrivé sur ce poste : lancez une synchronisation.";
            return false;
        }

        _identite = identite;
        _enseignant = EnseignantLigne.De(identite);
        AppliquerIdentite(identite);
        return true;
    }

    private void AppliquerIdentite(IdentiteEnseignant i)
    {
        NomAffiche = $"{i.Prenom} {i.Nom}";
        InitialesAffichees = PresentationFicheEnseignant.Initiales(i.Prenom, i.Nom);
        ActifAffiche = i.Actif;
        CodeAffiche = PresentationFicheEnseignant.Valeur(i.CodeEnseignant);
        ContratAffiche = PresentationFicheEnseignant.Valeur(i.StatutLibelle);
        SexeAffiche = PresentationFicheEnseignant.Valeur(i.Sexe);
        TelephoneAffiche = PresentationFicheEnseignant.Valeur(i.Telephone);
        EmailAffiche = PresentationFicheEnseignant.Valeur(i.Email);
        QualificationAffichee = PresentationFicheEnseignant.Valeur(i.Qualification);
        SpecialiteAffichee = PresentationFicheEnseignant.Valeur(i.Specialite);
        NumeroCarteIdentiteAffiche = PresentationFicheEnseignant.Valeur(i.NumeroCarteIdentite);
        ExperienceAffichee = PresentationFicheEnseignant.Experience(i.AnneesExperience);
        DossierCreeLe = PresentationFicheEnseignant.DossierCreeLe(i.DateCreation);
        TelephoneRenseigne = PresentationFicheEnseignant.EstRenseigne(i.Telephone);
        EmailRenseigne = PresentationFicheEnseignant.EstRenseigne(i.Email);
        CodeRenseigne = PresentationFicheEnseignant.EstRenseigne(i.CodeEnseignant);
        ResumeEntete = string.Join(" · ", new[] { i.CodeEnseignant, i.Specialite }.Where(PresentationFicheEnseignant.EstRenseigne).Select(t => t!.Trim()));
        FilAriane = ConstruireFilAriane();
    }

    // ====================================================================================================
    // Navigation et petites actions
    // ====================================================================================================

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    /// <summary>Le code-behind y copie le texte dans le presse-papiers (la plateforme n'a rien à faire dans le ViewModel), puis rappelle <see cref="SignalerResultatCopie"/>.</summary>
    public event EventHandler<string>? CopieDemandee;

    [RelayCommand]
    private void Retour() => NavigationDemandee?.Invoke(this, "enseignants");

    /// <summary>Clic sur « Enseignants » du fil d'Ariane (jusqu'ici aucun abonnement : le lien était mort).</summary>
    public void SurMaillonFilAriane(BreadcrumbItem maillon)
    {
        if (!maillon.EstCourant)
        {
            NavigationDemandee?.Invoke(this, "enseignants");
        }
    }

    [RelayCommand]
    private void AllerAOnglet(int? index)
    {
        if (index is { } i)
        {
            OngletIndex = i;
        }
    }

    [RelayCommand]
    private void FermerMessages()
    {
        MessageConfirmation = null;
        MessageEchec = null;
    }

    [RelayCommand]
    private void Copier(string? texte)
    {
        if (!string.IsNullOrWhiteSpace(texte) && texte != PresentationFicheEnseignant.NonRenseigne)
        {
            CopieDemandee?.Invoke(this, texte!);
        }
    }

    public void SignalerResultatCopie(bool reussi, string texte)
    {
        if (reussi)
        {
            Confirmer("Copié dans le presse-papiers.");
        }
        else
        {
            Echouer($"La copie n'a pas abouti. Sélectionnez le texte à la main : {texte}.");
        }
    }

    private void Confirmer(string message)
    {
        MessageEchec = null;
        MessageConfirmation = message;
    }

    private void Echouer(string message)
    {
        MessageConfirmation = null;
        MessageEchec = message;
    }

    /// <summary>"Emploi du temps" (menu « … » et carte).</summary>
    [RelayCommand]
    private void VoirEmploiDuTemps()
    {
        if (_enseignant is null) return;
        ContexteEmploiDuTempsEnseignant.Prochain = (_enseignant.Id, _enseignant.Nom);
        NavigationDemandee?.Invoke(this, "enseignants-emploi-du-temps");
    }

    /// <summary>« Créer son accès » (RAPPORT.md §143) : ouvre « Nouvel utilisateur » avec le rôle Enseignant et cette fiche déjà choisis.</summary>
    public bool PeutCreerAcces => GardeDroits.Autorise(CodesPermission.UtilisateurCreer);

    [RelayCommand]
    private void CreerAcces()
    {
        if (_enseignant is null || !PeutCreerAcces) return;
        GenieSoft.Client.ViewModels.Utilisateurs.UtilisateursNouveauViewModel.EnseignantPreselectionne = _enseignant.Id;
        NavigationDemandee?.Invoke(this, "utilisateurs-nouveau");
    }

    /// <summary>"Tableau de bord" : navigue vers le tableau de bord de cet enseignant (l'identité transmise est celle RELUE en base).</summary>
    [RelayCommand]
    private void VoirTableauDeBord()
    {
        if (_enseignant is null) return;
        ContexteTableauDeBordEnseignant.Prochain = _enseignant;
        NavigationDemandee?.Invoke(this, "enseignants-tableau-de-bord");
    }

    // ====================================================================================================
    // Modifier et statut
    // ====================================================================================================

    [RelayCommand]
    private async Task ModifierAsync()
    {
        if (_enseignant is null) return;
        if (!PeutModifier)
        {
            Echouer(GardeDroits.MessageRefus("modifier un enseignant"));
            return;
        }

        IReadOnlyList<StatutEnseignantApiDto> statuts;
        try
        {
            statuts = await _statuts.ObtenirStatutsEnseignantsAsync(CancellationToken.None);
        }
        catch (Exception)
        {
            Echouer($"Le formulaire de modification de {NomAffiche} n'a pas pu s'ouvrir : la liste des statuts n'a pas pu être lue. Réessayez.");
            return;
        }

        var vm = new ModifierEnseignantViewModel(_enseignant, statuts, _enseignants, _matieres);
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        if (enregistre != true)
        {
            return;
        }

        // Relecture en base : l'identité affichée, le fil d'Ariane, les matières et les passerelles (tableau de bord, emploi du temps) suivent la modification.
        await ApresChangementAsync($"Le dossier de {vm.Prenom} {vm.Nom} a été mis à jour.");
    }

    /// <summary>« Archiver » / « Réactiver » : un seul vocabulaire, une seule implémentation partagée avec la liste (<see cref="ChangementStatutEnseignant"/>).</summary>
    [RelayCommand]
    private async Task BasculerActifAsync()
    {
        if (_enseignant is null) return;

        var resultat = ActifAffiche ? await _changementStatut.ArchiverAsync(_enseignant) : await _changementStatut.ReactiverAsync(_enseignant);
        switch (resultat.Issue)
        {
            case IssueChangementStatut.Reussi:
                await ApresChangementAsync(resultat.Message!);
                break;
            case IssueChangementStatut.Echec:
                Echouer(resultat.Message!);
                break;
        }
    }

    private async Task ApresChangementAsync(string messageSucces)
    {
        Confirmer(messageSucces);
        if (await RelireIdentiteAsync())
        {
            await Task.WhenAll(Matieres.ChargerAsync(), Classes.ChargerAsync(), Planning.ChargerAsync());
            await Alertes.ChargerAsync();
        }
    }

    // ====================================================================================================
    // Documents
    // ====================================================================================================

    /// <summary>Appelé par le code-behind AVANT d'ouvrir le sélecteur de fichiers : vérifie le droit et, pour un remplacement, demande confirmation (l'ancien document est détruit).
    /// Faux : rien à faire (refus ou annulation) ; l'éventuel message d'échec est déjà posé.</summary>
    public async Task<bool> PreparerDepotAsync(DocumentCarte carte)
    {
        if (_enseignant is null) return false;
        if (!PeutDeposerDocument)
        {
            Echouer(GardeDroits.MessageRefus("déposer un document pour un enseignant"));
            return false;
        }

        if (!carte.Fourni)
        {
            return true;
        }

        return await ServiceModal.Instance.ConfirmerAsync(
            $"Remplacer le document « {carte.Libelle} » ?",
            $"Le fichier actuel « {carte.NomFichier} » sera remplacé par le nouveau et ne pourra pas être récupéré.",
            _ => Task.CompletedTask,
            texteConfirmer: "Remplacer",
            destructif: true);
    }

    /// <summary>Contrôle fait par le code-behind AVANT de lire le fichier (extension, taille). Pose le message d'échec et rend faux si le fichier est refusé.</summary>
    public bool AutoriserLectureFichier(string nomFichier, long tailleOctets)
    {
        var refus = ValidationDocumentEnseignant.ValiderAvantLecture(nomFichier, tailleOctets);
        if (refus is null)
        {
            return true;
        }

        Echouer(refus);
        return false;
    }

    /// <summary>Message quand le fichier choisi n'a pas pu être lu sur le disque (fichier déplacé, verrouillé, droit refusé).</summary>
    public void SignalerFichierIllisible(string nomFichier) =>
        Echouer($"Le fichier « {ValidationDocumentEnseignant.NettoyerNom(nomFichier)} » n'a pas pu être lu. Vérifiez qu'il existe toujours et qu'il n'est pas ouvert dans un autre programme, puis réessayez.");

    /// <summary>Dépose un document (diplôme ou contrat) : contrôle la SIGNATURE du fichier, l'envoie au serveur, relit les documents et annonce le résultat.</summary>
    public async Task DeposerDocumentAsync(DocumentCarte carte, string nomFichier, byte[] contenu)
    {
        if (_enseignant is null) return;
        if (!PeutDeposerDocument)
        {
            Echouer(GardeDroits.MessageRefus("déposer un document pour un enseignant"));
            return;
        }

        var controle = ValidationDocumentEnseignant.Valider(nomFichier, contenu);
        if (!controle.EstValide)
        {
            Echouer(controle.Message!);
            return;
        }

        EstEnCoursDepot = true;
        try
        {
            using var delai = new CancellationTokenSource(DelaiEnvoiDocument);
            contenu = Utilitaires.CompressionDocument.Reduire(contenu, controle.TypeContenu); // Travail 13c
            await _documents.DeposerDocumentAsync(_enseignant.Id, carte.Code, controle.NomFichier!, controle.TypeContenu!, contenu, delai.Token);
        }
        catch (Exception ex)
        {
            Echouer(ValidationDocumentEnseignant.MessageEchec(ex, ActionDocument.Deposer));
            return;
        }
        finally
        {
            EstEnCoursDepot = false;
        }

        Confirmer($"Le document « {carte.Libelle} » de {NomAffiche} a été enregistré ({GenieSoft.Domain.Regles.ReglesDocumentEnseignant.TailleLisible(contenu.Length)}).");
        await Documents.ChargerAsync();
        await Alertes.ChargerAsync();
    }

    /// <summary>Télécharge le contenu d'un document pour que le code-behind le fasse enregistrer par l'utilisateur. Null : refus ou échec, le message est déjà posé.</summary>
    public async Task<(string NomFichier, string TypeContenu, byte[] Contenu)?> TelechargerDocumentAsync(DocumentCarte carte)
    {
        if (_enseignant is null || carte.DocumentId is not { } documentId) return null;
        if (!PeutTelechargerDocument)
        {
            Echouer(GardeDroits.MessageRefus("consulter les documents d'un enseignant"));
            return null;
        }

        try
        {
            using var delai = new CancellationTokenSource(DelaiEnvoiDocument);
            return await _documents.TelechargerDocumentAsync(_enseignant.Id, documentId, delai.Token);
        }
        catch (Exception ex)
        {
            Echouer(ValidationDocumentEnseignant.MessageEchec(ex, ActionDocument.Telecharger));
            return null;
        }
    }

    /// <summary>Rappelé par le code-behind une fois le fichier téléchargé écrit (ou non) à l'emplacement choisi.</summary>
    public void SignalerResultatEnregistrement(bool reussi, string nomFichier)
    {
        if (reussi)
        {
            Confirmer($"Le document « {nomFichier} » a été enregistré sur ce poste.");
        }
        else
        {
            Echouer("Le fichier n'a pas pu être écrit à cet emplacement. Choisissez un autre dossier, puis réessayez.");
        }
    }
}
