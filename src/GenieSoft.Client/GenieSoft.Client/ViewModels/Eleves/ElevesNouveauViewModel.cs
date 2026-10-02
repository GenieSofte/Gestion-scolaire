using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Eleves;

/// <summary>
/// Alimente ElevesNouveauView : le formulaire d'inscription d'un nouvel
/// élève, appelant réellement POST /api/eleves — fusion du câblage Api de
/// l'ami avec la fidélité de transcription d'origine (eleves-nouveau.html,
/// 408 lignes).
///
/// Revue d'équipe du 2026-10-01 (RAPPORT.md §39) qui rend dynamiques les
/// derniers éléments statiques de cet écran :
/// - Photo : réellement capturée et stockée localement (IServicePhotoEleve,
///   jamais en base — seul le NOM de fichier l'est, voir Eleve.PhotoNomFichier).
///   Le FICHIER ne quitte pas cet appareil tant que la synchronisation de
///   fichiers n'existe pas ; le nom, lui, se synchronise comme un champ
///   scalaire ordinaire (mécanisme générique, aucune modification requise).
/// - Lieu de naissance / Établissement précédent : réellement envoyés et
///   persistés désormais (ils ne l'étaient pas avant cette revue).
/// - Régime : RETIRÉ (décision d'équipe) — aucun module ne le consomme
///   nulle part dans la base de code (ni Finances, ni aucun autre), le
///   garder aurait menti à l'utilisateur sur ce qui est vraiment enregistré.
/// - Tuteur principal : désormais réellement orchestré (POST /api/tuteurs
///   puis POST /api/eleves-tuteurs), même patron que AjouterTuteurViewModel
///   (Nom complet scindé en Prénom/Nom, Email retiré — TuteurDto ne porte
///   aucun champ Email côté backend —, Responsable du paiement/Contact
///   d'urgence ajoutés). Bloc entièrement optionnel : vide, aucun tuteur
///   n'est créé ; rempli, Prénom/Nom/Téléphone deviennent obligatoires.
/// - "Annuler" et le maillon "Élèves" du fil d'Ariane ramènent réellement à
///   la liste (IDemandeNavigation, même contrat que le reste du projet).
///
/// Recommandation d'équipe du 2026-10-02 (fusion partielle avec l'écran
/// "Nouvelle inscription") : un bloc "Classe" optionnel a été ajouté
/// ci-dessous. Rempli, il déclenche POST /api/inscriptions (TypeInscription
/// = Nouvelle) juste après la création de l'élève — même patron que le bloc
/// Tuteur (appel chaîné, non bloquant pour le reste si lui-même échoue).
/// L'écran "Nouvelle inscription" reste nécessaire et n'est PAS retiré : il
/// sert aux réinscriptions et transferts d'élèves déjà existants, deux cas
/// que cette création ne couvre pas.
/// </summary>
public partial class ElevesNouveauViewModel : ViewModelBase, IDemandeNavigation
{
    /// <summary>Format tolérant (chiffres, espaces, "+", parenthèses, tirets,
    /// 6 à 20 caractères — même borne que Tuteur.TelephonePrincipal côté
    /// backend) : rejette un texte manifestement non numérique, sans imposer
    /// une forme précise (indicatifs internationaux variables).</summary>
    private static readonly Regex FormatTelephone = new(@"^[0-9+()\s.-]{6,20}$", RegexOptions.Compiled);

    private readonly IEleveRepository _serviceEleves;
    private readonly IStatutEleveRepository _serviceStatutsEleves;
    private readonly ITuteurRepository _serviceTuteurs;
    private readonly IEleveTuteurRepository _serviceElevesTuteurs;
    private readonly IClasseRepository _serviceClasses;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IServicePhotoEleve _servicePhoto;

    public event EventHandler<string>? NavigationDemandee;

    /// <summary>Fil d'Ariane (eleves-nouveau.html:78-82).</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } =
    [
        new("Élèves", false),
        new("Nouvel élève", true),
    ];

    public ObservableCollection<StatutEleveApiDto> StatutsDisponibles { get; } = [];
    public ObservableCollection<ClasseApiDto> ClassesDisponibles { get; } = [];

    [ObservableProperty]
    public partial bool EstChargementStatuts { get; set; } = true;

    [ObservableProperty]
    public partial bool EstEnvoiEnCours { get; set; }

    // ---------- Photo (eleves-nouveau.html:92-99) ----------

    /// <summary>Nom du fichier déjà enregistré par IServicePhotoEleve — ce qui
    /// part réellement dans CreerEleveApiRequest.PhotoNomFichier.</summary>
    [ObservableProperty]
    public partial string? PhotoNomFichier { get; set; }

    /// <summary>Chemin local complet pour l'aperçu (CheminFichierEnBitmapConverter,
    /// ElevesNouveauView.axaml) — distinct de PhotoNomFichier : jamais stocké
    /// nulle part, recalculé à chaque capture.</summary>
    [ObservableProperty]
    public partial string? PhotoCheminApercu { get; set; }

    [ObservableProperty]
    public partial string? PhotoErreur { get; set; }

    // ---------- Identité (eleves-nouveau.html:91-154) ----------

    /// <summary>Généré automatiquement côté Api dans la maquette d'origine —
    /// en réalité, POST /api/eleves exige un matricule fourni par
    /// l'appelant (voir CreerEleveApiRequest.NumeroMatricule).</summary>
    [ObservableProperty]
    public partial string Matricule { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? MatriculeErreur { get; set; }

    [ObservableProperty]
    public partial string Prenom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? PrenomErreur { get; set; }

    [ObservableProperty]
    public partial string Nom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NomErreur { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? DateNaissance { get; set; }

    [ObservableProperty]
    public partial string? DateNaissanceErreur { get; set; }

    /// <summary>Réellement envoyé et persisté depuis la revue du 2026-10-01
    /// (RAPPORT.md §39) — Eleve.LieuNaissance existe désormais côté Domain.</summary>
    [ObservableProperty]
    public partial string LieuNaissance { get; set; } = string.Empty;

    /// <summary>Index sélectionné du ComboBox Sexe (0=Féminin, 1=Masculin,
    /// -1=aucun). Réellement optionnel côté Api (Eleve.Sexe est nullable) :
    /// aucune erreur n'est calculée sur ce champ — écart assumé par rapport
    /// à la maquette d'origine (qui l'affichait comme visuellement
    /// obligatoire sans jamais le valider non plus), plus exact que
    /// l'hypothèse initiale de C4.</summary>
    [ObservableProperty]
    public partial int SexeIndex { get; set; } = -1;

    // ---------- Scolarité ----------

    /// <summary>Chargé depuis GET /api/statuts-eleves.</summary>
    [ObservableProperty]
    public partial StatutEleveApiDto? StatutSelectionne { get; set; }

    [ObservableProperty]
    public partial string? StatutErreur { get; set; }

    /// <summary>Bloc "Classe" optionnel (2026-10-02, recommandation d'équipe —
    /// voir le commentaire de tête). Non nul, déclenche POST /api/inscriptions
    /// juste après la création de l'élève (TypeInscription = Nouvelle,
    /// AnneeScolaireId repris de ClasseApiDto.AnneeScolaireId — une classe
    /// appartient toujours à une seule année, demander les deux séparément
    /// aurait été redondant). Aucune erreur de validation : laisser vide
    /// est un choix légitime (affecter plus tard depuis "Nouvelle
    /// inscription"), pas un oubli à signaler.</summary>
    [ObservableProperty]
    public partial ClasseApiDto? ClasseSelectionnee { get; set; }

    /// <summary>Réellement envoyé et persisté depuis la revue du 2026-10-01
    /// (RAPPORT.md §39) — Eleve.EtablissementPrecedent existe désormais
    /// côté Domain. "Régime" de la maquette d'origine est RETIRÉ (décision
    /// d'équipe, même revue) : aucun module ne le consomme nulle part.</summary>
    [ObservableProperty]
    public partial string EtablissementPrecedent { get; set; } = string.Empty;

    // ---------- Tuteur principal (eleves-nouveau.html:181-209) ----------
    //
    // Réellement orchestré depuis la revue du 2026-10-01 (RAPPORT.md §39),
    // même patron que AjouterTuteurViewModel (Views/Modals) : POST
    // /api/tuteurs puis POST /api/eleves-tuteurs, séquentiellement, APRÈS
    // la création de l'élève (qui fournit l'EleveId requis par le second
    // appel). Bloc entièrement optionnel — voir BlocTuteurEstRempli.

    [ObservableProperty]
    public partial string TuteurPrenom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? TuteurPrenomErreur { get; set; }

    [ObservableProperty]
    public partial string TuteurNom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? TuteurNomErreur { get; set; }

    /// <summary>Lien avec l'élève (:189-197) : pas d'option vide, "Père"
    /// déjà sélectionné par défaut -> SelectedIndex initial 0 — ne compte
    /// donc jamais seul pour décider si le bloc tuteur est "rempli" (voir
    /// BlocTuteurEstRempli, basé sur Prénom/Nom/Téléphone uniquement).</summary>
    [ObservableProperty]
    public partial int TuteurRelationIndex { get; set; }

    [ObservableProperty]
    public partial string TuteurTel { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? TuteurTelErreur { get; set; }

    /// <summary>Réel côté Api (Tuteur.EstPayeur) mais absent de la maquette
    /// d'origine — ajouté car l'Api l'expose et le rendre éditable coûte une
    /// case à cocher (même raisonnement que AjouterTuteurViewModel).</summary>
    [ObservableProperty]
    public partial bool TuteurEstPayeur { get; set; }

    /// <summary>Réel côté Api (EleveTuteur.ContactUrgence), même raisonnement
    /// que TuteurEstPayeur.</summary>
    [ObservableProperty]
    public partial bool TuteurContactUrgence { get; set; }

    // ---------- Barre d'action ----------

    [ObservableProperty]
    public partial string StatutFormulaire { get; set; } = "Aucune modification enregistrée";

    // ---------- markDirty (eleves-nouveau.html:304-306) ----------
    //
    // Un partial void On<Propriete>Changed par champ de formulaire (pas les
    // propriétés d'erreur ni StatutFormulaire lui-même) — même patron que
    // ConnexionViewModel/MainViewModel. Le bloc Tuteur marque aussi le
    // formulaire modifié (l'utilisateur voit "Modifications non
    // enregistrées" dès qu'il y touche), même s'il reste optionnel : la
    // barre de statut reflète la saisie, pas seulement ce qui sera transmis.

    partial void OnMatriculeChanged(string value) => MarquerModifie();
    partial void OnPrenomChanged(string value) => MarquerModifie();
    partial void OnNomChanged(string value) => MarquerModifie();
    partial void OnDateNaissanceChanged(DateTimeOffset? value) => MarquerModifie();
    partial void OnLieuNaissanceChanged(string value) => MarquerModifie();
    partial void OnSexeIndexChanged(int value) => MarquerModifie();
    partial void OnStatutSelectionneChanged(StatutEleveApiDto? value) => MarquerModifie();
    partial void OnEtablissementPrecedentChanged(string value) => MarquerModifie();
    partial void OnClasseSelectionneeChanged(ClasseApiDto? value) => MarquerModifie();
    partial void OnTuteurPrenomChanged(string value) => MarquerModifie();
    partial void OnTuteurNomChanged(string value) => MarquerModifie();
    partial void OnTuteurRelationIndexChanged(int value) => MarquerModifie();
    partial void OnTuteurTelChanged(string value) => MarquerModifie();
    partial void OnTuteurEstPayeurChanged(bool value) => MarquerModifie();
    partial void OnTuteurContactUrgenceChanged(bool value) => MarquerModifie();

    private void MarquerModifie() => StatutFormulaire = "Modifications non enregistrées";

    public ElevesNouveauViewModel() : this(
        ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IStatutEleveRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<ITuteurRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IEleveTuteurRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IServicePhotoEleve>())
    {
    }

    public ElevesNouveauViewModel(
        IEleveRepository serviceEleves, IStatutEleveRepository serviceStatutsEleves,
        ITuteurRepository serviceTuteurs, IEleveTuteurRepository serviceElevesTuteurs,
        IClasseRepository serviceClasses, IInscriptionRepository serviceInscriptions,
        IServicePhotoEleve servicePhoto)
    {
        _serviceEleves = serviceEleves;
        _serviceStatutsEleves = serviceStatutsEleves;
        _serviceTuteurs = serviceTuteurs;
        _serviceElevesTuteurs = serviceElevesTuteurs;
        _serviceClasses = serviceClasses;
        _serviceInscriptions = serviceInscriptions;
        _servicePhoto = servicePhoto;
        _ = ChargerReferencesAsync();
    }

    private async Task ChargerReferencesAsync()
    {
        EstChargementStatuts = true;

        if (!SessionUtilisateur.EstConnecte)
        {
            StatutFormulaire = "Vous devez être connecté pour inscrire un élève.";
            EstChargementStatuts = false;
            return;
        }

        try
        {
            var statuts = await _serviceStatutsEleves.ObtenirStatutsElevesAsync(CancellationToken.None);
            StatutsDisponibles.Clear();
            foreach (var statut in statuts) StatutsDisponibles.Add(statut);

            var classes = await _serviceClasses.ObtenirClassesAsync(CancellationToken.None);
            ClassesDisponibles.Clear();
            foreach (var classe in classes) ClassesDisponibles.Add(classe);
        }
        catch (AppelApiEchoueException ex)
        {
            StatutFormulaire = $"Impossible de charger les statuts d'élève : {ex.Message}";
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
            EstChargementStatuts = false;
        }
    }

    /// <summary>Appelé par le code-behind de la vue après que l'utilisateur a
    /// choisi un fichier (le sélecteur de fichiers Avalonia.Platform.Storage
    /// est une dépendance de plateforme, elle n'a rien à faire ici — même
    /// séparation que EnseignantsFicheView/EnseignantsFicheViewModel pour le
    /// dépôt de documents).</summary>
    public async Task DefinirPhotoAsync(string nomFichierOriginal, byte[] contenu)
    {
        PhotoErreur = null;
        try
        {
            using var flux = new MemoryStream(contenu);
            var nomFichier = await _servicePhoto.EnregistrerAsync(flux, nomFichierOriginal, CancellationToken.None);
            PhotoNomFichier = nomFichier;
            PhotoCheminApercu = _servicePhoto.ResoudreChemin(nomFichier);
            MarquerModifie();
        }
        catch (PhotoInvalideException ex)
        {
            PhotoErreur = ex.Message;
        }
    }

    /// <summary>Vide seulement si Prénom, Nom ET Téléphone sont tous vides —
    /// TuteurRelationIndex (toujours 0 par défaut) ne compte jamais seul.</summary>
    private bool BlocTuteurEstRempli() =>
        !string.IsNullOrWhiteSpace(TuteurPrenom) || !string.IsNullOrWhiteSpace(TuteurNom) || !string.IsNullOrWhiteSpace(TuteurTel);

    private static string TuteurRelationTexte(int index) => index switch
    {
        0 => "Père",
        1 => "Mère",
        2 => "Tuteur légal",
        _ => "Autre",
    };

    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnvoiEnCours) NavigationDemandee?.Invoke(this, "eleves");
    }

    /// <summary>Appelé par le code-behind de la vue sur Breadcrumb.MaillonClique
    /// (le maillon "Élèves", jamais le maillon courant "Nouvel élève").</summary>
    public void RetournerVersListe()
    {
        if (!EstEnvoiEnCours) NavigationDemandee?.Invoke(this, "eleves");
    }

    /// <summary>
    /// eleves-nouveau.html:372-389 (submit du formulaire) : vide toutes les
    /// erreurs, les recalcule champ par champ, puis appelle réellement
    /// POST /api/eleves si tout est valide. Seuls les champs que l'Api
    /// accepte aujourd'hui (Matricule/Prenom/Nom/DateNaissance/Statut/Sexe/
    /// LieuNaissance/EtablissementPrecedent/PhotoNomFichier) sont envoyés.
    /// Le bloc Tuteur, optionnel, est orchestré APRÈS la création de
    /// l'élève — voir la gestion d'erreur dédiée ci-dessous.
    /// </summary>
    [RelayCommand]
    private async Task Inscrire()
    {
        MatriculeErreur = string.IsNullOrWhiteSpace(Matricule) ? "Le matricule est obligatoire." : null;
        PrenomErreur = string.IsNullOrWhiteSpace(Prenom) ? "Le prénom est obligatoire." : null;
        NomErreur = string.IsNullOrWhiteSpace(Nom) ? "Le nom est obligatoire." : null;
        DateNaissanceErreur = DateNaissance is null ? "La date de naissance est obligatoire." : null;
        StatutErreur = StatutSelectionne is null ? "Choisissez un statut." : null;

        var tuteurRempli = BlocTuteurEstRempli();
        if (tuteurRempli)
        {
            TuteurPrenomErreur = string.IsNullOrWhiteSpace(TuteurPrenom) ? "Le prénom du tuteur est obligatoire dès qu'un champ tuteur est renseigné." : null;
            TuteurNomErreur = string.IsNullOrWhiteSpace(TuteurNom) ? "Le nom du tuteur est obligatoire dès qu'un champ tuteur est renseigné." : null;
            TuteurTelErreur = string.IsNullOrWhiteSpace(TuteurTel)
                ? "Le téléphone du tuteur est obligatoire dès qu'un champ tuteur est renseigné."
                : !FormatTelephone.IsMatch(TuteurTel) ? "Ce numéro de téléphone n'est pas valide." : null;
        }
        else
        {
            TuteurPrenomErreur = null;
            TuteurNomErreur = null;
            TuteurTelErreur = null;
        }

        if (MatriculeErreur is not null || PrenomErreur is not null || NomErreur is not null
            || DateNaissanceErreur is not null || StatutErreur is not null
            || TuteurPrenomErreur is not null || TuteurNomErreur is not null || TuteurTelErreur is not null)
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

        EstEnvoiEnCours = true;
        StatutFormulaire = "Enregistrement…";
        Guid eleveId;
        try
        {
            var requete = new CreerEleveApiRequest(
                Matricule, Prenom, Nom, DateNaissance!.Value.Date, StatutSelectionne!.Id, sexe,
                string.IsNullOrWhiteSpace(LieuNaissance) ? null : LieuNaissance,
                string.IsNullOrWhiteSpace(EtablissementPrecedent) ? null : EtablissementPrecedent,
                PhotoNomFichier);
            eleveId = await _serviceEleves.CreerEleveAsync(requete, CancellationToken.None);
        }
        catch (AppelApiEchoueException ex)
        {
            StatutFormulaire = ex.Message;
            return;
        }
        catch (DomainException ex)
        {
            StatutFormulaire = ex.Message;
            return;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            StatutFormulaire = TraducteurErreurs.VersMessageHumain(ex);
            return;
        }
        catch (DbUpdateException)
        {
            StatutFormulaire = "Ce numéro matricule est déjà utilisé.";
            return;
        }
        finally
        {
            EstEnvoiEnCours = false;
        }

        // L'élève est créé à partir d'ici : jamais revenir en arrière ni
        // effacer cette confirmation, même si la classe ou le tuteur échoue
        // ensuite — sinon l'utilisateur, croyant que rien n'a été
        // enregistré, soumettrait le même matricule une seconde fois.
        var classeChoisie = ClasseSelectionnee;

        Matricule = string.Empty;
        Prenom = string.Empty;
        Nom = string.Empty;
        DateNaissance = null;
        LieuNaissance = string.Empty;
        SexeIndex = -1;
        StatutSelectionne = null;
        EtablissementPrecedent = string.Empty;
        ClasseSelectionnee = null;
        PhotoNomFichier = null;
        PhotoCheminApercu = null;
        PhotoErreur = null;

        var avertissements = new List<string>();

        if (classeChoisie is not null)
        {
            try
            {
                await _serviceInscriptions.CreerInscriptionAsync(
                    new CreerInscriptionApiRequest(eleveId, classeChoisie.AnneeScolaireId, classeChoisie.Id, TypeInscriptionApi.Nouvelle),
                    CancellationToken.None);
            }
            catch (AppelApiEchoueException ex)
            {
                avertissements.Add($"L'affectation à la classe n'a pas pu être enregistrée : {ex.Message} — faites-le depuis \"Nouvelle inscription\".");
            }
            catch (DomainException ex)
            {
                avertissements.Add($"L'affectation à la classe n'a pas pu être enregistrée : {ex.Message} — faites-le depuis \"Nouvelle inscription\".");
            }
            catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
            {
                avertissements.Add($"L'affectation à la classe n'a pas pu être enregistrée : {TraducteurErreurs.VersMessageHumain(ex)} — faites-le depuis \"Nouvelle inscription\".");
            }
        }

        if (!tuteurRempli)
        {
            StatutFormulaire = ComposerMessageSucces(avertissements);
            return;
        }

        try
        {
            var tuteurId = await _serviceTuteurs.CreerTuteurAsync(
                new CreerTuteurApiRequest(
                    TuteurPrenom, TuteurNom, TuteurTel,
                    TuteurRelationTexte(TuteurRelationIndex),
                    TelephoneSecondaire: null,
                    TuteurEstPayeur),
                CancellationToken.None);

            await _serviceElevesTuteurs.CreerEleveTuteurAsync(
                new CreerEleveTuteurApiRequest(eleveId, tuteurId, TuteurContactUrgence, OrdrePriorite: null),
                CancellationToken.None);

            TuteurPrenom = string.Empty;
            TuteurNom = string.Empty;
            TuteurRelationIndex = 0;
            TuteurTel = string.Empty;
            TuteurEstPayeur = false;
            TuteurContactUrgence = false;
        }
        catch (AppelApiEchoueException ex)
        {
            avertissements.Add($"Le tuteur n'a pas pu être enregistré : {ex.Message} — ajoutez-le depuis la fiche de l'élève.");
        }
        catch (DomainException ex)
        {
            avertissements.Add($"Le tuteur n'a pas pu être enregistré : {ex.Message} — ajoutez-le depuis la fiche de l'élève.");
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            avertissements.Add($"Le tuteur n'a pas pu être enregistré : {TraducteurErreurs.VersMessageHumain(ex)} — ajoutez-le depuis la fiche de l'élève.");
        }

        StatutFormulaire = ComposerMessageSucces(avertissements);
    }

    /// <summary>"Élève inscrit avec succès." suivi, s'il y en a, des
    /// avertissements des blocs optionnels (Classe, Tuteur) qui ont échoué —
    /// jamais l'inverse : l'élève existe bel et bien à ce stade, quoi qu'il
    /// arrive aux deux blocs qui en dépendent.</summary>
    private static string ComposerMessageSucces(List<string> avertissements) =>
        avertissements.Count == 0
            ? "Élève inscrit avec succès."
            : "Élève inscrit avec succès. " + string.Join(" ", avertissements);
}
