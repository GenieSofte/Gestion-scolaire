using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Classes;

/// <summary>
/// Alimente ClassesFicheView : la fiche détail d'une classe
/// (classes-fiche.html, 328 lignes). L'identité affichée (NomAffiche,
/// TypeAffiche, TitulaireAffiche, EffectifAffiche, SalleAffichee, la carte
/// "Matières et enseignants" et "Élèves de la classe") vient de
/// ContexteFicheClasse.Prochain quand la navigation arrive de
/// ClassesListeViewModel ; à défaut, elle retombe sur la même classe de
/// démonstration qu'avant ce câblage ("3ème A") — même patron
/// qu'ElevesFicheViewModel/EnseignantsFicheViewModel.
///
/// Retravaillée le 2026-09-20 : contrairement aux fiches Élèves/Enseignants,
/// cette fiche charge désormais des données réellement asynchrones (comme
/// ClassesListeViewModel) — "Matières et enseignants" (TOUTES les
/// affectations de la classe, pas seulement le titulaire) et "Élèves de la
/// classe" (via Inscriptions croisées avec Eleves, plafonné à 10 comme la
/// maquette d'origine) n'existent pas dans le contexte transmis par la
/// liste, elles viennent d'un second aller-retour Api. "Modifier",
/// "Voir les élèves" et "Emploi du temps" sont désormais câblés (même
/// commandes que ClassesListeViewModel, dupliquées ici : cette fiche est une
/// destination de navigation à part entière, pas un sous-état de la liste).
///
/// Niveau et Année scolaire du panneau "Informations générales" sont résolus
/// (2026-09-30, corrige un niveau figé en dur affichant "3ème" quelle que
/// soit la classe réelle) via ClasseCarte.NiveauClasseId/AnneeScolaireId,
/// croisés avec INiveauClasseRepository/IAnneeScolaireRepository dans
/// ChargerAsync — même patron asynchrone que Matieres/Eleves ci-dessous, donc
/// affichés une fois le chargement terminé plutôt que dans le constructeur.
///
/// "Présence aujourd'hui" (Point 7.1 de l'audit, 2026-10-20) : remplace
/// "8/10 présents · 96,4 % établissement · 5 septembre 2026" (en dur) par le
/// vrai décompte du jour via IPresenceRepository — voir
/// RafraichirPresenceAujourdhui. "Faire l'appel" navigue désormais vers
/// l'écran Présences réel (Point 11) avec cette classe présélectionnée
/// (ContextePresencesClasse) — jusqu'ici inerte, "cible un écran qui n'existe
/// pas encore" selon le commentaire d'origine, devenu faux depuis le Point 11.
/// </summary>
public sealed partial class ClassesFicheViewModel : ViewModelBase, IDemandeNavigation
{
    // Sections selon les droits (RAPPORT.md §148) : le Comptable ne voit ni l'appel du jour ni l'emploi du temps.
    public bool VoitPresences { get; } = GardeDroits.Autorise(CodesPermission.PresenceConsulter);
    public bool VoitEmploiDuTemps { get; } = GardeDroits.Autorise(CodesPermission.CreneauEdtConsulter);

    private readonly IAffectationEnseignantRepository _serviceAffectations;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IMatiereRepository _serviceMatieres;
    private readonly IEnseignantRepository _serviceEnseignants;
    private readonly IEleveRepository _serviceEleves;
    private readonly IClasseRepository _serviceClasses;
    private readonly INiveauClasseRepository _serviceNiveauxClasses;
    private readonly IAnneeScolaireRepository _serviceAnneesScolaires;
    private readonly IPresenceRepository _servicePresences;
    private readonly ICreneauEdtRepository _serviceCreneaux;
    private readonly ClasseCarte? _classe;

    private IReadOnlyList<EnseignantApiDto> _enseignantsDisponibles = [];
    private IReadOnlyList<MatiereApiDto> _matieresDisponibles = [];
    private IReadOnlyList<AffectationEnseignantApiDto> _affectationsDeLaClasse = [];

    [ObservableProperty]
    public partial string NomAffiche { get; set; }

    public string TypeAffiche { get; }

    /// <summary>« Faire l'appel » : <c>presence.creer</c> (2026-10-28).</summary>
    public bool PeutFaireAppel { get; } = GardeDroits.Autorise(CodesPermission.PresenceCreer);

    /// <summary>« Modifier », « Archiver la classe », « Réactiver » (2026-10-30) : mêmes droits que ServiceClassesLocal.</summary>
    public bool PeutModifier { get; } = GardeDroits.Autorise(CodesPermission.ClasseModifier);
    public bool PeutArchiver { get; } = GardeDroits.Autorise(CodesPermission.ClasseArchiver);

    [ObservableProperty]
    public partial string EffectifAffiche { get; set; }

    [ObservableProperty]
    public partial string SalleAffichee { get; set; }

    [ObservableProperty]
    public partial string CycleAffiche { get; set; }

    [ObservableProperty]
    public partial string TitulaireAffiche { get; set; }

    [ObservableProperty]
    public partial string NiveauAffiche { get; set; } = "—";

    [ObservableProperty]
    public partial string AnneeScolaireAffichee { get; set; } = "—";

    /// <summary>Fil d'Ariane (classes-fiche.html:78-82). Le premier maillon
    /// ("Classes") navigue vers classes.html dans la maquette ; la vraie
    /// navigation entre écrans est hors périmètre de cette phase, donc
    /// EstCourant=false suffit à lui donner le style "lien" sans jamais rien
    /// déclencher au clic — même patron qu'ElevesFicheViewModel.FilAriane.</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; }

    [ObservableProperty]
    public partial bool EstChargement { get; set; } = true;

    public ObservableCollection<MatiereLigne> Matieres { get; } = [];
    public ObservableCollection<EleveClasseLigne> Eleves { get; } = [];

    [ObservableProperty]
    public partial string TexteAffichageEleves { get; set; } = string.Empty;

    /// <summary>Confirmation de "Modifier" — les champs affichés sont
    /// désormais réappliqués en place après un enregistrement réussi (voir
    /// ModifierAsync), même patron que BasculerActifAsync sur les fiches
    /// Élève/Enseignant. Avant une première revue (2026-10-04, RAPPORT.md
    /// §45), le résultat de la modale était entièrement ignoré, aucun
    /// message n'était affiché ni en succès ni en échec ; cette revue avait
    /// ajouté un message invitant à revenir à la liste, devenu inutile
    /// maintenant que la fiche se met à jour elle-même.</summary>
    [ObservableProperty]
    public partial string? MessageConfirmation { get; set; }

    // Chaque message part aussi en notification flottante (RAPPORT §204) ; les propriétés restent pour les tests.
    partial void OnMessageConfirmationChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Succes(value); }

    /// <summary>Point 7.5 de l'audit (2026-10-19, mécanisme transverse Archiver/
    /// Réactiver) — le bouton "Archiver la classe" du menu "…" était jusqu'ici
    /// entièrement inerte (aucune Command).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstActive))]
    [NotifyPropertyChangedFor(nameof(EstArchivee))]
    public partial bool EstSupprime { get; set; }

    public bool EstActive => !EstSupprime;
    public bool EstArchivee => EstSupprime;

    /// <summary>Carte "Présence aujourd'hui" (Point 7.1 de l'audit) — remplace les valeurs en
    /// dur ("8/10 présents", "96,4 % établissement", "5 septembre 2026") par le vrai décompte
    /// du jour pour cette classe, via IPresenceRepository. true seulement si au moins une
    /// Presence existe pour aujourd'hui (distingue "appel déjà fait" de "0 % de présence").</summary>
    [ObservableProperty]
    public partial bool AAppelAujourdhui { get; set; }

    [ObservableProperty]
    public partial string NombrePresentsAffiche { get; set; } = "—";

    [ObservableProperty]
    public partial string EffectifPresenceAffiche { get; set; } = string.Empty;

    [ObservableProperty]
    public partial decimal TauxPresenceAujourdhui { get; set; }

    [ObservableProperty]
    public partial string TauxPresenceAffiche { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string DetailPresenceAffiche { get; set; } = string.Empty;

    /// <summary>Carte « Emploi du temps » (Point 7.1 de l'audit) : volume horaire de la semaine et jours
    /// occupés, calculés depuis les vrais créneaux de la classe — « 20 h de cours par semaine, du lundi
    /// au vendredi. » était un texte figé, identique pour toutes les classes. « — » tant que rien n'est chargé.</summary>
    [ObservableProperty]
    public partial string ResumeEmploiDuTemps { get; set; } = "—";

    public ClassesFicheViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IAffectationEnseignantRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IMatiereRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IEnseignantRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<INiveauClasseRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IPresenceRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<ICreneauEdtRepository>())
    {
    }

    public ClassesFicheViewModel(
        IAffectationEnseignantRepository serviceAffectations,
        IInscriptionRepository serviceInscriptions,
        IMatiereRepository serviceMatieres,
        IEnseignantRepository serviceEnseignants,
        IEleveRepository serviceEleves,
        IClasseRepository serviceClasses,
        INiveauClasseRepository serviceNiveauxClasses,
        IAnneeScolaireRepository serviceAnneesScolaires,
        IPresenceRepository servicePresences,
        ICreneauEdtRepository serviceCreneaux)
    {
        _serviceAffectations = serviceAffectations;
        _serviceInscriptions = serviceInscriptions;
        _serviceMatieres = serviceMatieres;
        _serviceEnseignants = serviceEnseignants;
        _serviceEleves = serviceEleves;
        _serviceClasses = serviceClasses;
        _serviceNiveauxClasses = serviceNiveauxClasses;
        _serviceAnneesScolaires = serviceAnneesScolaires;
        _servicePresences = servicePresences;
        _serviceCreneaux = serviceCreneaux;

        _classe = ContexteFicheClasse.Prochain;
        ContexteFicheClasse.Prochain = null;
        _origine = ContexteFicheClasse.Origine;
        ContexteFicheClasse.Origine = null;

        NomAffiche = _classe?.Nom ?? "—";
        TypeAffiche = _classe?.TypeEnseignementLibelle ?? "—";
        EffectifAffiche = _classe?.TexteEffectif ?? "—";
        SalleAffichee = _classe?.Salle ?? "—";
        CycleAffiche = _classe?.CycleLibelle ?? "—";
        TitulaireAffiche = _classe?.ATitulaire == true
            ? $"{_classe.TitulaireNom} · {_classe.TitulaireMatiere}"
            : "Aucun titulaire assigné";
        EstSupprime = _classe?.EstSupprime ?? false;

        FilAriane =
        [
            new(_origine?.Libelle ?? "Classes", false),
            new(NomAffiche, true),
        ];

        _ = ChargerAsync();
    }

    private async Task ChargerAsync()
    {
        EstChargement = true;

        if (_classe is null || !SessionUtilisateur.EstConnecte)
        {
            EstChargement = false;
            return;
        }

        try
        {
            var ct = CancellationToken.None;
            var tacheAffectations = _serviceAffectations.ObtenirAffectationsEnseignantsAsync(ct);
            var tacheMatieres = _serviceMatieres.ObtenirMatieresAsync(ct);
            var tacheEnseignants = _serviceEnseignants.ObtenirEnseignantsAsync(ct);
            var tacheInscriptions = _serviceInscriptions.ObtenirInscriptionsAsync(ct);
            var tacheEleves = _serviceEleves.ObtenirElevesAsync(ct);
            var tacheNiveaux = _serviceNiveauxClasses.ObtenirNiveauxClassesAsync(ct);
            var tacheAnnees = _serviceAnneesScolaires.ObtenirAnneesScolairesAsync(ct);
            var tachePresences = _servicePresences.ObtenirPresencesAsync(ct);
            var tacheCreneaux = _serviceCreneaux.ObtenirCreneauxAsync(_classe.Id, null, ct);
            await Task.WhenAll(tacheAffectations, tacheMatieres, tacheEnseignants, tacheInscriptions, tacheEleves, tacheNiveaux, tacheAnnees, tachePresences, tacheCreneaux);

            ResumeEmploiDuTemps = ResumeEmploiDuTempsClasse.Rediger(tacheCreneaux.Result);

            NiveauAffiche = tacheNiveaux.Result.FirstOrDefault(n => n.Id == _classe.NiveauClasseId)?.Nom ?? "—";
            AnneeScolaireAffichee = tacheAnnees.Result.FirstOrDefault(a => a.Id == _classe.AnneeScolaireId)?.Libelle ?? "—";

            _enseignantsDisponibles = tacheEnseignants.Result;
            _matieresDisponibles = tacheMatieres.Result;
            var nomsEnseignants = tacheEnseignants.Result.ToDictionary(e => e.Id, e => $"{e.Prenom} {e.Nom}");
            var nomsMatieres = tacheMatieres.Result.ToDictionary(m => m.Id, m => m.Nom);

            _affectationsDeLaClasse = tacheAffectations.Result.Where(a => a.ClasseId == _classe.Id).ToList();

            // Le titulaire affiché suit les affectations réelles, y compris après « Modifier » (la carte
            // transmise à l'ouverture ne bouge pas) : le professeur principal de la classe, sinon aucun.
            var titulaire = _affectationsDeLaClasse.FirstOrDefault(a => a.ProfesseurPrincipal);
            TitulaireAffiche = titulaire is null
                ? "Aucun titulaire assigné"
                : $"{nomsEnseignants.GetValueOrDefault(titulaire.EnseignantId, "—")} · {nomsMatieres.GetValueOrDefault(titulaire.MatiereId, "—")}";

            Matieres.Clear();
            foreach (var affectation in _affectationsDeLaClasse)
            {
                var matiere = nomsMatieres.GetValueOrDefault(affectation.MatiereId, "—");
                var enseignant = nomsEnseignants.GetValueOrDefault(affectation.EnseignantId, "—");
                var coefficient = affectation.Coefficient?.ToString("0.##") ?? "—";
                Matieres.Add(new MatiereLigne(matiere, enseignant, coefficient));
            }

            var elevesParId = tacheEleves.Result.ToDictionary(e => e.Id);
            // Élèves actifs seulement, une fois chacun : même compte que la carte de la classe (ReglesEffectif).
            var elevesDeLaClasse = tacheInscriptions.Result
                .Where(i => i.ClasseId == _classe.Id)
                .Select(i => elevesParId.GetValueOrDefault(i.EleveId))
                .Where(e => e is { Actif: true })
                .Select(e => e!)
                .DistinctBy(e => e.Id)
                .ToList();

            Eleves.Clear();
            foreach (var eleve in elevesDeLaClasse.Take(10))
            {
                Eleves.Add(new EleveClasseLigne($"{eleve.Prenom} {eleve.Nom}", eleve.MatriculeAffiche));
            }

            TexteAffichageEleves = elevesDeLaClasse.Count == 0
                ? "Aucun élève inscrit."
                : $"{Eleves.Count} sur {elevesDeLaClasse.Count} élève(s) affiché(s).";

            RafraichirPresenceAujourdhui(tachePresences.Result, elevesDeLaClasse.Count);
        }
        catch (AppelApiEchoueException)
        {
            // Les listes détaillées restent vides plutôt que de bloquer
            // l'affichage du reste de la fiche (identité déjà connue via
            // ContexteFicheClasse) — même tolérance que le reste de cette
            // fiche, entièrement démonstratif hors de ces deux listes.
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            // Les listes détaillées restent vides plutôt que de bloquer
            // l'affichage du reste de la fiche (identité déjà connue via
            // ContexteFicheClasse) — même tolérance que le reste de cette
            // fiche, entièrement démonstratif hors de ces deux listes.
        }
        finally
        {
            EstChargement = false;
        }
    }

    /// <summary>Point 7.1 de l'audit — remplace "8/10 présents · 96,4 % établissement · 5
    /// septembre 2026" (en dur) par le vrai décompte du jour pour cette classe. Distingue
    /// explicitement "aucun appel fait aujourd'hui" (aucune Presence pour cette classe à la
    /// date du jour) de "0 % de présence" (appel fait, personne présent) — les deux auraient
    /// sinon affiché le même "0" trompeur.</summary>
    private void RafraichirPresenceAujourdhui(IReadOnlyList<PresenceApiDto> presences, int effectifClasse)
    {
        if (_classe is null) return;

        var presencesAujourdhui = presences.Where(p => p.ClasseId == _classe.Id && p.Date.Date == DateTime.Today).ToList();
        var dateAffichee = DateTime.Today.ToString("d MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("fr-FR"));
        AAppelAujourdhui = presencesAujourdhui.Count > 0;

        if (!AAppelAujourdhui)
        {
            NombrePresentsAffiche = "—";
            EffectifPresenceAffiche = effectifClasse > 0 ? $" sur {effectifClasse} élève(s)" : string.Empty;
            TauxPresenceAujourdhui = 0;
            TauxPresenceAffiche = "Appel non fait";
            DetailPresenceAffiche = $"Aucun appel enregistré pour cette classe · {dateAffichee}";
            return;
        }

        var nombrePresents = presencesAujourdhui.Count(p => p.Statut == StatutPresenceApi.Present);
        var nombreAbsents = presencesAujourdhui.Count(p => p.Statut == StatutPresenceApi.Absent);
        var nombreRetards = presencesAujourdhui.Count(p => p.Statut == StatutPresenceApi.Retard);
        var taux = effectifClasse > 0 ? Math.Round(nombrePresents * 100m / effectifClasse, 1) : 0m;

        NombrePresentsAffiche = nombrePresents.ToString();
        EffectifPresenceAffiche = $" / {effectifClasse} présents";
        TauxPresenceAujourdhui = taux;
        TauxPresenceAffiche = $"{taux:0.#} % de présence";

        var details = new List<string>();
        if (nombreAbsents > 0) details.Add(nombreAbsents == 1 ? "1 absent" : $"{nombreAbsents} absents");
        if (nombreRetards > 0) details.Add(nombreRetards == 1 ? "1 retard" : $"{nombreRetards} retards");
        DetailPresenceAffiche = (details.Count == 0 ? "Aucun absent ni retard" : string.Join(", ", details)) + $" · {dateAffichee}";
    }

    /// <summary>"Faire l'appel" (carte "Présence aujourd'hui", Point 7.1 de l'audit) —
    /// jusqu'ici inerte, "cible un écran qui n'existe pas encore" selon le commentaire
    /// d'origine ; l'écran Présences existe désormais (Point 11), donc présélection de cette
    /// classe via ContextePresencesClasse, même patron que VoirEmploiDuTemps ci-dessus.</summary>
    [RelayCommand]
    private void FaireAppel()
    {
        if (_classe is null) return;
        ContextePresencesClasse.Prochain = _classe.Id;
        NavigationDemandee?.Invoke(this, "presences");
    }

    /// <summary>Permet à cette fiche de demander une navigation (Élèves
    /// filtrés, Emploi du temps) sans passer par la liste — même contrat
    /// qu'IDemandeNavigation partout ailleurs dans ce projet.</summary>
    public event EventHandler<string>? NavigationDemandee;

    /// <summary>Écran d'où la fiche a été ouverte (tableau de bord enseignant…) ; null = liste des classes.</summary>
    private readonly OrigineNavigation? _origine;

    public string LibelleRetour => _origine?.LibelleRetour ?? "Retour à la liste des classes";

    /// <summary>Bouton retour de l'en-tête : il était inerte (aucune commande) jusqu'au 2026-10-27.</summary>
    [RelayCommand]
    private void Retour()
    {
        _origine?.PreparerRetour?.Invoke();
        NavigationDemandee?.Invoke(this, _origine?.Route ?? "classes");
    }

    /// <summary>"Voir les élèves" (menu "…") et "Voir tous les élèves" (carte
    /// "Élèves de la classe") : même navigation filtrée que
    /// ClassesListeViewModel.VoirElevesDeLaClasseCommand.</summary>
    [RelayCommand]
    private void VoirLesEleves()
    {
        if (_classe is null) return;
        ContexteFiltreClasseEleves.Prochain = (_classe.Id, _classe.Nom);
        NavigationDemandee?.Invoke(this, "eleves");
    }

    /// <summary>"Emploi du temps" (menu "…" et carte latérale) : même
    /// navigation que ClassesListeViewModel.VoirEmploiDuTempsCommand.</summary>
    [RelayCommand]
    private void VoirEmploiDuTemps()
    {
        if (_classe is null) return;
        ContexteEmploiDuTempsClasse.Prochain = (_classe.Id, _classe.Nom);
        NavigationDemandee?.Invoke(this, "classes-emploi-du-temps");
    }

    /// <summary>"Modifier" (bouton d'en-tête) : même modale que
    /// ClassesListeViewModel.ModifierClasseCommand. Les champs affichés
    /// sont réappliqués après un enregistrement réussi (même patron que
    /// BasculerActifAsync sur les fiches Élève/Enseignant) — TypeAffiche
    /// n'est pas concerné, ModifierClasseViewModel ne permet pas de changer
    /// le type d'enseignement d'une classe existante.</summary>
    [RelayCommand]
    private async Task ModifierAsync()
    {
        if (_classe is null) return;
        MessageConfirmation = null;
        var vm = new ModifierClasseViewModel(_classe, _enseignantsDisponibles, _matieresDisponibles, _affectationsDeLaClasse, _serviceClasses, _serviceAffectations);
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);

        if (enregistre == true)
        {
            NomAffiche = vm.Nom;
            // Même repli que le constructeur (_classe?.Salle ?? "—") :
            // pas une vraie donnée de démonstration ici, juste la valeur de
            // repli déjà utilisée pour "aucune salle renseignée".
            SalleAffichee = string.IsNullOrWhiteSpace(vm.SalleHabituelle) ? "—" : vm.SalleHabituelle;
            CycleAffiche = (CycleApi)vm.CycleIndex switch
            {
                CycleApi.Primaire => "Primaire",
                CycleApi.College => "Collège",
                CycleApi.Lycee => "Lycée",
                CycleApi.Prescolaire => "Jardin d'enfants",
                _ => string.Empty,
            };
            EffectifAffiche = vm.EffectifMaximum is { } capacite
                ? $"{_classe.EffectifActuel} / {(int)capacite} élèves"
                : $"{_classe.EffectifActuel} élève(s) inscrit(s)";

            // Matières, enseignants et titulaire ont pu changer : relecture des affectations de la classe.
            await ChargerAsync();

            MessageConfirmation = $"{NomAffiche} a été modifiée avec succès.";
        }
    }

    /// <summary>"Archiver la classe" (menu "…", Point 7.5 de l'audit) — même
    /// patron que ClassesListeViewModel.ArchiverClasseAsync.</summary>
    [RelayCommand]
    private async Task ArchiverAsync()
    {
        if (_classe is null) return;
        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            "Archiver cette classe ?",
            $"{NomAffiche} sera archivée et ne sera plus visible dans la liste des classes actives.",
            ct => _serviceClasses.ArchiverClasseAsync(_classe.Id, ct),
            texteConfirmer: "Archiver",
            destructif: true);

        if (confirme)
        {
            EstSupprime = true;
            MessageConfirmation = $"{NomAffiche} a été archivée.";
        }
    }

    /// <summary>"Réactiver" (menu "…", visible seulement sur une classe
    /// archivée) : même permission que l'archivage.</summary>
    [RelayCommand]
    private async Task ReactiverAsync()
    {
        if (_classe is null) return;
        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            "Réactiver cette classe ?",
            $"{NomAffiche} redeviendra visible dans la liste des classes actives.",
            ct => _serviceClasses.ReactiverClasseAsync(_classe.Id, ct),
            texteConfirmer: "Réactiver");

        if (confirme)
        {
            EstSupprime = false;
            MessageConfirmation = $"{NomAffiche} est de nouveau active.";
        }
    }
}
