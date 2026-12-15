using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Inscriptions;

/// <summary>
/// Alimente InscriptionsNouveauView, appelant réellement POST /api/inscriptions.
///
/// Cet écran n'existe dans AUCUNE maquette d'origine : ni eleves.html/
/// eleves-fiche.html, ni classes.html/classes-fiche.html ne prévoient de
/// formulaire pour inscrire un élève dans une classe (seule une
/// "Désinscription" inerte figure sur ElevesFicheView, jamais l'inverse).
/// Découvert comme un vrai trou fonctionnel en branchant Présences (l'appel
/// a besoin d'inscriptions réelles pour lister les élèves d'une classe) :
/// construit ici à la demande de l'utilisateur, sans maquette de référence —
/// un formulaire minimal (Élève, Classe, Type d'inscription — l'année
/// scolaire exigée par CreerInscriptionCommand part de la classe choisie
/// depuis le 2026-10-02, voir plus bas).
///
/// Recommandation d'équipe du 2026-10-02 : champ Élève rendu filtrant
/// (<see cref="TermeRechercheEleve"/>/<see cref="ElevesFiltres"/>) plutôt que
/// de filtrer par classe choisie — un établissement de plus de 1000 élèves
/// rendait le menu déroulant plat impraticable. Filtrer par classe a été
/// explicitement écarté : à l'inscription "Nouvelle", l'élève n'a encore
/// AUCUNE classe, et pour "Transfert" ce serait sa classe ACTUELLE (celle
/// qu'il quitte) qu'il faudrait filtrer, pas celle choisie ici (celle qu'il
/// rejoint) — deux logiques différentes pour un seul champ, pour un gain qui
/// ne couvrirait qu'1 cas sur 3. Même patron de recherche que
/// ElevesListeViewModel.AppliquerFiltre (Nom/Prénom/Matricule, insensible à
/// la casse).
///
/// Audit/revue d'équipe du 2026-10-02 (RAPPORT.md §39.14) :
/// - "Annuler" et le fil d'Ariane ne faisaient RIEN avant cette revue
///   (aucun Command, aucun abonnement MaillonClique) — corrigé avec le même
///   patron que ElevesNouveauViewModel (IDemandeNavigation).
/// - Le champ "Année scolaire", demandé séparément de "Classe", pouvait
///   diverger silencieusement d'elle (une Classe n'appartient pourtant
///   qu'à une seule année, voir ClasseApiDto.AnneeScolaireId) : retiré, pas
///   seulement validé — l'année part désormais TOUJOURS de la classe
///   choisie, la divergence devient structurellement impossible plutôt que
///   détectée après coup.
/// - Validation vivante (ValiderEleve/ValiderClasse, même patron que
///   ElevesNouveauViewModel) + avertissement non bloquant si l'élève a déjà
///   une inscription pour l'année de la classe choisie (le serveur reste
///   seul juge final via InscriptionDejaExistanteException).
/// - "Type d'inscription" perd son astérisque "obligatoire" : son
///   ComboBox n'a pas d'état "aucun" (SelectedIndex par défaut = 0), donc
///   rien ne peut jamais y manquer — le marquer obligatoire ne décrivait
///   aucune validation réelle.
///
/// Revue d'équipe du 2026-10-02 (RAPPORT.md §39.15) : messages de succès/
/// échec personnalisés — "Inscription enregistrée avec succès." ne nommait
/// ni l'élève, ni la classe, ni le type d'inscription, et un échec perdait
/// ce contexte encore plus (juste ex.Message). Élève/Classe/Type sont
/// désormais capturés AVANT l'envoi (EleveSelectionne/ClasseSelectionnee
/// repassent à null après un succès) pour nommer précisément qui et quoi
/// dans les deux cas.
/// </summary>
public partial class InscriptionsNouveauViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IEleveRepository _serviceEleves;
    private readonly IClasseRepository _serviceClasses;

    /// <summary>(ÉlèveId, AnnéeScolaireId) déjà inscrits, chargés une fois au
    /// démarrage de l'écran (GET /api/inscriptions) — alimente l'avertissement
    /// non bloquant d'<see cref="InscriptionAvertissement"/>. Jamais la
    /// source de vérité : seul le serveur tranche réellement
    /// (InscriptionDejaExistanteException).</summary>
    private readonly HashSet<(Guid EleveId, Guid AnneeScolaireId)> _inscriptionsExistantes = [];

    public event EventHandler<string>? NavigationDemandee;

    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } =
    [
        new("Élèves", false),
        new("Nouvelle inscription", true),
    ];

    public ObservableCollection<EleveApiDto> ElevesDisponibles { get; } = [];
    public ObservableCollection<ClasseApiDto> ClassesDisponibles { get; } = [];

    /// <summary>Travail 23 : dit pourquoi la liste des classes est vide.</summary>
    public string? AideClasse => ListeEnCascade.MessageAucuneClasse(ClassesDisponibles.Count);

    /// <summary>Vue filtrée d'<see cref="ElevesDisponibles"/>, recalculée
    /// depuis elle à chaque frappe dans <see cref="TermeRechercheEleve"/> —
    /// jamais l'inverse. C'est elle, pas ElevesDisponibles, que le ComboBox
    /// Élève affiche.</summary>
    public ObservableCollection<EleveApiDto> ElevesFiltres { get; } = [];

    [ObservableProperty]
    public partial string TermeRechercheEleve { get; set; } = string.Empty;

    partial void OnTermeRechercheEleveChanged(string value) => AppliquerFiltreEleves();

    private void AppliquerFiltreEleves()
    {
        var visibles = string.IsNullOrWhiteSpace(TermeRechercheEleve)
            ? ElevesDisponibles.AsEnumerable()
            : ElevesDisponibles.Where(e =>
                e.Nom.Contains(TermeRechercheEleve, StringComparison.OrdinalIgnoreCase) ||
                e.Prenom.Contains(TermeRechercheEleve, StringComparison.OrdinalIgnoreCase) ||
                (e.NumeroMatricule?.Contains(TermeRechercheEleve, StringComparison.OrdinalIgnoreCase) ?? false));

        ElevesFiltres.Clear();
        foreach (var eleve in visibles) ElevesFiltres.Add(eleve);
    }

    [ObservableProperty]
    public partial bool EstChargementReferences { get; set; } = true;

    [ObservableProperty]
    public partial bool EstEnvoiEnCours { get; set; }

    [ObservableProperty]
    public partial EleveApiDto? EleveSelectionne { get; set; }

    [ObservableProperty]
    public partial string? EleveErreur { get; set; }

    [ObservableProperty]
    public partial ClasseApiDto? ClasseSelectionnee { get; set; }

    [ObservableProperty]
    public partial string? ClasseErreur { get; set; }

    /// <summary>Non bloquant, contrairement à <see cref="EleveErreur"/>/
    /// <see cref="ClasseErreur"/> : une inscription existe peut-être déjà
    /// pour cet élève sur l'année de la classe choisie (collision probable,
    /// pas certaine tant que le serveur n'a pas tranché).</summary>
    [ObservableProperty]
    public partial string? InscriptionAvertissement { get; set; }

    /// <summary>Index du ComboBox Type d'inscription (0=Nouvelle,
    /// 1=Réinscription, 2=Transfert — même correspondance directe que
    /// ClassesNouveauViewModel.CycleIndex avec CycleApi). Jamais "obligatoire"
    /// au sens validé : SelectedIndex n'a pas d'état "aucun", rien ne peut
    /// donc jamais y manquer (voir le commentaire de tête).</summary>
    [ObservableProperty]
    public partial int TypeInscriptionIndex { get; set; }

    [ObservableProperty]
    public partial string StatutFormulaire { get; set; } = "Aucune modification enregistrée";

    /// <summary>Classe complète, l'administrateur peut inscrire quand même (RAPPORT.md §136) : le message à confirmer, null sinon.
    /// Effacé dès que l'élève ou la classe change, pour qu'une confirmation ne vaille jamais pour un autre choix.</summary>
    [ObservableProperty]
    public partial string? DepassementAConfirmer { get; set; }

    partial void OnEleveSelectionneChanged(EleveApiDto? value)
    {
        DepassementAConfirmer = null;
        ValiderEleve();
        MettreAJourInscriptionAvertissement();
        MarquerModifie();
    }

    partial void OnClasseSelectionneeChanged(ClasseApiDto? value)
    {
        DepassementAConfirmer = null;
        ValiderClasse();
        MettreAJourInscriptionAvertissement();
        MarquerModifie();
    }

    partial void OnTypeInscriptionIndexChanged(int value) => MarquerModifie();

    private void MarquerModifie() => StatutFormulaire = "Modifications non enregistrées";

    private void ValiderEleve() =>
        EleveErreur = EleveSelectionne is null ? "L'élève est obligatoire." : null;

    private void ValiderClasse() =>
        ClasseErreur = ClasseSelectionnee is null ? "La classe est obligatoire." : null;

    private void MettreAJourInscriptionAvertissement() =>
        InscriptionAvertissement = EleveSelectionne is not null && ClasseSelectionnee is not null
            && _inscriptionsExistantes.Contains((EleveSelectionne.Id, ClasseSelectionnee.AnneeScolaireId))
            ? "Cet élève a déjà une inscription pour l'année scolaire de cette classe — vérifiez avant d'enregistrer."
            : null;

    public InscriptionsNouveauViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>())
    {
    }

    public InscriptionsNouveauViewModel(
        IInscriptionRepository serviceInscriptions, IEleveRepository serviceEleves,
        IClasseRepository serviceClasses)
    {
        _serviceInscriptions = serviceInscriptions;
        _serviceEleves = serviceEleves;
        _serviceClasses = serviceClasses;
        _ = ChargerReferencesAsync();
    }

    private async Task ChargerReferencesAsync()
    {
        EstChargementReferences = true;

        if (!SessionUtilisateur.EstConnecte)
        {
            StatutFormulaire = "Vous devez être connecté pour inscrire un élève.";
            EstChargementReferences = false;
            return;
        }

        try
        {
            var eleves = await _serviceEleves.ObtenirElevesAsync(CancellationToken.None);
            ElevesDisponibles.Clear();
            foreach (var eleve in eleves) ElevesDisponibles.Add(eleve);
            AppliquerFiltreEleves();

            var classes = await _serviceClasses.ObtenirClassesAsync(CancellationToken.None);
            ClassesDisponibles.Clear();
            // Travail 23 : seulement les classes de l'année affichée, pour ne jamais confondre deux « 3e A » d'années différentes.
            foreach (var classe in ListeEnCascade.ClassesDeLAnneeAffichee(classes)) ClassesDisponibles.Add(classe);
            OnPropertyChanged(nameof(AideClasse));

            // Avertissement non bloquant de double inscription (RAPPORT.md
            // §39.14) — voir InscriptionAvertissement. Chargé une seule fois
            // ici, jamais réinterrogé à chaque changement de sélection.
            var inscriptions = await _serviceInscriptions.ObtenirInscriptionsAsync(CancellationToken.None);
            _inscriptionsExistantes.Clear();
            foreach (var inscription in inscriptions) _inscriptionsExistantes.Add((inscription.EleveId, inscription.AnneeScolaireId));
        }
        catch (AppelApiEchoueException ex)
        {
            StatutFormulaire = $"Impossible de charger les données de référence : {ex.Message}";
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            StatutFormulaire = $"Impossible de charger les données de référence : {TraducteurErreurs.VersMessageHumain(ex)}";
        }
        finally
        {
            EstChargementReferences = false;
        }
    }

    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnvoiEnCours) NavigationDemandee?.Invoke(this, "eleves");
    }

    /// <summary>Appelé par le code-behind de la vue sur Breadcrumb.MaillonClique
    /// (le maillon "Élèves", jamais le maillon courant "Nouvelle inscription") —
    /// même contrat que ElevesNouveauViewModel.RetournerVersListe.</summary>
    public void RetournerVersListe()
    {
        if (!EstEnvoiEnCours) NavigationDemandee?.Invoke(this, "eleves");
    }

    [RelayCommand]
    private Task Creer() => CreerAsync(forcerDepassementCapacite: false);

    /// <summary>« Inscrire quand même » : visible seulement après un refus pour classe complète, pour un administrateur.</summary>
    [RelayCommand]
    private Task InscrireQuandMeme() => DepassementAConfirmer is null ? Task.CompletedTask : CreerAsync(forcerDepassementCapacite: true);

    private async Task CreerAsync(bool forcerDepassementCapacite)
    {
        DepassementAConfirmer = null;
        ValiderEleve();
        ValiderClasse();

        if (EleveErreur is not null || ClasseErreur is not null)
        {
            StatutFormulaire = "Corrigez les champs en rouge avant d’enregistrer";
            return;
        }

        // Capturés avant l'envoi : Eleve/ClasseSelectionnee sont remis à null
        // en cas de succès (voir plus bas), le message — succès OU échec —
        // doit pourtant nommer précisément qui et quoi, pas rester générique
        // (RAPPORT.md §39.15).
        var eleveNom = $"{EleveSelectionne!.Prenom} {EleveSelectionne.Nom}";
        var classeNom = ClasseSelectionnee!.Nom;
        var typeTexte = TypeInscriptionTexte(TypeInscriptionIndex);

        EstEnvoiEnCours = true;
        StatutFormulaire = "Enregistrement…";
        try
        {
            // L'année scolaire part TOUJOURS de la classe choisie (RAPPORT.md
            // §39.14) — jamais d'un champ séparé qui pourrait diverger d'elle.
            var requete = new CreerInscriptionApiRequest(
                EleveSelectionne.Id, ClasseSelectionnee.AnneeScolaireId, ClasseSelectionnee.Id, (TypeInscriptionApi)TypeInscriptionIndex,
                forcerDepassementCapacite);
            await _serviceInscriptions.CreerInscriptionAsync(requete, CancellationToken.None);

            _inscriptionsExistantes.Add((EleveSelectionne.Id, ClasseSelectionnee.AnneeScolaireId));

            EleveSelectionne = null;
            ClasseSelectionnee = null;
            TypeInscriptionIndex = 0;
            TermeRechercheEleve = string.Empty;

            // Même raisonnement que ElevesNouveauViewModel.Inscrire (RAPPORT.md
            // §39.13) : vider les champs vient de les faire revalider "en
            // erreur" (obligatoires, désormais vides) — un formulaire qu'on
            // vient de vider après un succès ne doit pas s'afficher en rouge
            // avant même que l'utilisateur y retouche.
            EleveErreur = null;
            ClasseErreur = null;
            InscriptionAvertissement = null;

            StatutFormulaire = forcerDepassementCapacite
                ? $"Inscription de {eleveNom} dans {classeNom} ({typeTexte}) enregistrée au-delà de la capacité de la classe. Le dépassement est noté au journal d'audit."
                : $"Inscription de {eleveNom} dans {classeNom} ({typeTexte}) enregistrée avec succès."; ServiceNotifications.Instance.Succes(StatutFormulaire);
        }
        catch (ClasseCompleteException ex)
        {
            StatutFormulaire = $"Impossible d'inscrire {eleveNom} : {ex.Message}"; ServiceNotifications.Instance.Echec(StatutFormulaire);
            if (ex.PeutForcer)
                DepassementAConfirmer = $"La classe {ex.ClasseNom} est complète ({ex.Effectif}/{ex.Capacite} élèves). En tant qu'administrateur, vous pouvez inscrire {eleveNom} quand même : la classe comptera {ex.Effectif + 1} élèves, et le dépassement sera noté au journal d'audit.";
        }
        catch (AppelApiEchoueException ex)
        {
            StatutFormulaire = $"Impossible d'inscrire {eleveNom} dans {classeNom} : {ex.Message}"; ServiceNotifications.Instance.Echec(StatutFormulaire);
        }
        catch (DomainException ex)
        {
            StatutFormulaire = $"Impossible d'inscrire {eleveNom} dans {classeNom} : {ex.Message}"; ServiceNotifications.Instance.Echec(StatutFormulaire);
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            StatutFormulaire = $"Impossible d'inscrire {eleveNom} dans {classeNom} : {TraducteurErreurs.VersMessageHumain(ex)}";
            ServiceNotifications.Instance.Echec(StatutFormulaire, () => CreerAsync(forcerDepassementCapacite)); // double inscription refusée côté serveur
        }
        finally
        {
            EstEnvoiEnCours = false;
        }
    }

    private static string TypeInscriptionTexte(int index) => index switch
    {
        0 => "Nouvelle",
        1 => "Réinscription",
        2 => "Transfert",
        _ => "Nouvelle",
    };
}
