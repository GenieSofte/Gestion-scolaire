using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Domain.Exceptions;

using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Classes;

/// <summary>Les 3 positions du filtre de statut (Point 7.5 de l'audit, mécanisme transverse
/// Archiver/Réactiver) — même idiome que FiltreStatutEleve.</summary>
public enum FiltreStatutClasse { Tous, Actives, Archivees }

/// <summary>
/// Alimente ClassesListeView avec les classes réelles de l'établissement du
/// poste (GET /api/classes via <see cref="ServiceClasses"/>), groupées par
/// cycle (Primaire/Collège/Lycée — le vrai enum Cycle, pas les deux
/// collections figées ClassesCollege/ClassesLycee de la première
/// transcription) : un groupe vide reste caché plutôt que d'afficher un
/// titre de section au-dessus d'une grille vide.
///
/// Retravaillé le 2026-09-20 pour aligner cet écran sur le patron déjà
/// validé d'ElevesListeViewModel/EnseignantsListeViewModel : cliquer une
/// carte (voir ClassesListeView.axaml.cs, SurClicCarte — un ItemsControl n'a
/// pas de SelectedItem comme une ListBox) ouvre un volet de consultation
/// flottant (<see cref="CarteConsultee"/>) qui donne accès à la fiche
/// complète via <see cref="ContexteFicheClasse"/> et la route
/// "classes-fiche".
///
/// Retravaillé une seconde fois le même jour pour enrichir chaque carte de
/// deux données réelles supplémentaires (voir le commentaire de tête de
/// ClasseCarte pour le détail et le "Salle" volontairement laissé de côté) :
/// titulaire (professeur principal + matière, via
/// IAffectationEnseignantRepository + IEnseignantRepository +
/// IMatiereRepository) et effectif réel (via IInscriptionRepository). Les 4
/// appels sont lancés en parallèle (Task.WhenAll) puis croisés en mémoire —
/// aucun endpoint dédié "classes avec effectif" n'existe côté Api.
///
/// Revue d'équipe du 2026-10-04 (RAPPORT.md §43, même audit qu'Élèves/
/// Enseignants — §39.17/§40) qui rend réels 4 éléments jusqu'ici inertes ou
/// absents, tous résolus côté client, sans aucun endpoint nouveau (la liste
/// complète est déjà en mémoire, offline-first) :
/// - Recherche (<see cref="TermeRecherche"/>) : filtre réel sur
///   nom/salle/titulaire, insensible à la casse, appliqué dans les 3 groupes.
/// - Tri (<see cref="TrierParNomCommand"/>) : alphabétique sur le nom, au
///   sein de chaque cycle.
/// - Sélection + "Exporter" (barre de sélection groupée) : CSV réel des
///   cartes cochées (voir <see cref="ConstruireExportCsv"/>) — cette capacité
///   n'existait pas du tout sur cet écran (ni même désactivée), contrairement
///   à Élèves/Enseignants.
/// - Message de succès après "Modifier" (<see cref="MessageConfirmation"/>) :
///   la liste se rechargeait jusqu'alors silencieusement.
///
/// "Dupliquer {année en cours}" (Point 7.4 de l'audit, 2026-10-22) : était inerte, son
/// libellé « 2025-2026 » écrit en dur. Il copie désormais la structure de l'année en cours
/// (classes actives, matières, enseignants) vers l'année suivante — voir
/// <see cref="DuplicationStructureAnnee"/> et <see cref="DupliquerAnneeAsync"/>.
/// </summary>
public partial class ClassesListeViewModel : ViewModelBase, IDemandeNavigation
{
    // Actions affichées selon les droits (RAPPORT.md §148).
    public bool PeutCreer { get; } = GardeDroits.Autorise(CodesPermission.ClasseCreer);
    public bool PeutModifier { get; } = GardeDroits.Autorise(CodesPermission.ClasseModifier);
    public bool PeutArchiver { get; } = GardeDroits.Autorise(CodesPermission.ClasseArchiver);
    public bool VoitEmploiDuTemps { get; } = GardeDroits.Autorise(CodesPermission.CreneauEdtConsulter);

    private readonly IClasseRepository _serviceClasses;
    private readonly IAffectationEnseignantRepository _serviceAffectations;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IMatiereRepository _serviceMatieres;
    private readonly IEnseignantRepository _serviceEnseignants;
    private readonly IAnneeScolaireRepository _serviceAnneesScolaires;
    private readonly IEleveRepository? _serviceEleves;
    private readonly DuplicationStructureAnnee _duplication;

    /// <summary>Classes, affectations et années telles que chargées (non filtrées) : la
    /// duplication d'une année en a besoin telles quelles, indépendamment du filtre affiché.</summary>
    private IReadOnlyList<ClasseApiDto> _classesApi = [];
    private IReadOnlyList<AffectationEnseignantApiDto> _affectationsApi = [];
    private AnneeScolaireApiDto? _anneeSource;
    private AnneeScolaireApiDto? _anneeCible;

    /// <summary>Enseignants/matières chargés par ChargerClassesAsync, réutilisés
    /// tels quels par ModifierClasseAsync pour peupler les ComboBox de la
    /// modale — pas de second appel réseau pour ces mêmes données.</summary>
    private IReadOnlyList<EnseignantApiDto> _enseignantsDisponibles = [];
    private IReadOnlyList<MatiereApiDto> _matieresDisponibles = [];

    /// <summary>Toutes les classes chargées, non filtrées — c'est à partir de
    /// cette liste que <see cref="AppliquerFiltre"/> reconstruit
    /// ClassesPrimaire/ClassesCollege/ClassesLycee (les collections
    /// effectivement affichées) à chaque changement de recherche/tri.</summary>
    private readonly List<ClasseCarte> _toutesLesClasses = [];

    [ObservableProperty]
    public partial string TermeRecherche { get; set; } = string.Empty;

    partial void OnTermeRechercheChanged(string value) => AppliquerFiltre();

    /// <summary>Position du segmented control de statut (Tous/Actives/Archivées), même idiome
    /// qu'ElevesListeViewModel.FiltreStatut.</summary>
    [ObservableProperty]
    public partial FiltreStatutClasse FiltreStatut { get; set; } = FiltreStatutClasse.Tous;

    partial void OnFiltreStatutChanged(FiltreStatutClasse value) => AppliquerFiltre();

    /// <summary>Sens du tri alphabétique par nom, appliqué au sein de chaque
    /// cycle — même idiome qu'EnseignantsListeViewModel.TriDescendant.</summary>
    [ObservableProperty]
    public partial bool TriDescendant { get; set; }

    [RelayCommand]
    private void TrierParNom()
    {
        TriDescendant = !TriDescendant;
        AppliquerFiltre();
    }

    /// <summary>Filtre (recherche sur nom/salle/titulaire) puis trie —
    /// reconstruit les 3 collections affichées à partir de
    /// <see cref="_toutesLesClasses"/>. Les cases cochées (EstSelectionne)
    /// sont des propriétés des cartes elles-mêmes : filtrer/trier ne les
    /// perd jamais, contrairement à une reconstruction depuis l'Api.</summary>
    private void AppliquerFiltre()
    {
        IEnumerable<ClasseCarte> visibles = FiltreStatut switch
        {
            FiltreStatutClasse.Actives => _toutesLesClasses.Where(c => c.EstActive),
            FiltreStatutClasse.Archivees => _toutesLesClasses.Where(c => c.EstArchivee),
            _ => _toutesLesClasses,
        };

        if (!string.IsNullOrWhiteSpace(TermeRecherche))
        {
            visibles = visibles.Where(c =>
                c.Nom.Contains(TermeRecherche, StringComparison.OrdinalIgnoreCase) ||
                (c.Salle is not null && c.Salle.Contains(TermeRecherche, StringComparison.OrdinalIgnoreCase)) ||
                (c.TitulaireNom is not null && c.TitulaireNom.Contains(TermeRecherche, StringComparison.OrdinalIgnoreCase)));
        }

        visibles = TriDescendant
            ? visibles.OrderByDescending(c => c.Nom, StringComparer.OrdinalIgnoreCase)
            : visibles.OrderBy(c => c.Nom, StringComparer.OrdinalIgnoreCase);

        var visiblesListe = visibles.ToList();

        ClassesPrimaire.Clear();
        ClassesCollege.Clear();
        ClassesLycee.Clear();
        ClassesPrescolaire.Clear();
        foreach (var carte in visiblesListe)
        {
            switch (carte.Cycle)
            {
                case CycleApi.Primaire: ClassesPrimaire.Add(carte); break;
                case CycleApi.College: ClassesCollege.Add(carte); break;
                case CycleApi.Lycee: ClassesLycee.Add(carte); break;
                case CycleApi.Prescolaire: ClassesPrescolaire.Add(carte); break;
            }
        }

        GroupePrimaireVisible = ClassesPrimaire.Count > 0;
        GroupeCollegeVisible = ClassesCollege.Count > 0;
        GroupeLyceeVisible = ClassesLycee.Count > 0;
        GroupePrescolaireVisible = ClassesPrescolaire.Count > 0;
    }

    /// <summary>Classe actuellement consultée dans le volet latéral — posée
    /// par ClassesListeView.axaml.cs (SurClicCarte) au clic sur une carte.
    /// Null referme le volet. Même patron que
    /// ElevesListeViewModel.LigneConsultee/EnseignantsListeViewModel.LigneConsultee.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OuvrirFicheCompleteCommand))]
    public partial ClasseCarte? CarteConsultee { get; set; }

    /// <summary>Referme le volet de consultation (bouton "X" du volet).</summary>
    [RelayCommand]
    private void FermerConsultation() => CarteConsultee = null;

    /// <summary>Bouton "Ouvrir la fiche complète" du volet : transmet
    /// <see cref="CarteConsultee"/> à ClassesFicheViewModel via
    /// <see cref="ContexteFicheClasse"/> puis demande la navigation vers la
    /// route "classes-fiche" enregistrée dans MainViewModel.</summary>
    [RelayCommand(CanExecute = nameof(PeutOuvrirFicheComplete))]
    private void OuvrirFicheComplete()
    {
        if (CarteConsultee is null) return;
        ContexteFicheClasse.Prochain = CarteConsultee;
        NavigationDemandee?.Invoke(this, "classes-fiche");
    }

    private bool PeutOuvrirFicheComplete() => CarteConsultee is not null;

    /// <summary>Bouton "Voir la classe" de la carte (classes.css:15) :
    /// raccourci direct vers la fiche complète, sans passer par le volet —
    /// prend la carte en paramètre (CommandParameter="{Binding}") plutôt que
    /// de dépendre de CarteConsultee, puisqu'il vit dans le DataTemplate de
    /// la carte, pas dans le volet.</summary>
    [RelayCommand]
    private void OuvrirFicheDepuisCarte(ClasseCarte carte)
    {
        ContexteFicheClasse.Prochain = carte;
        NavigationDemandee?.Invoke(this, "classes-fiche");
    }

    /// <summary>"Voir les élèves" (menu "…" de la carte) : navigation réelle
    /// vers l'écran Élèves, filtrée sur cette classe — voir
    /// ContexteFiltreClasseEleves, consommé par ElevesListeViewModel.</summary>
    [RelayCommand]
    private void VoirElevesDeLaClasse(ClasseCarte carte)
    {
        ContexteFiltreClasseEleves.Prochain = (carte.Id, carte.Nom);
        NavigationDemandee?.Invoke(this, "eleves");
    }

    /// <summary>"Emploi du temps" (menu "…" de la carte) : navigation réelle
    /// vers l'écran Emploi du temps, pour cette classe — voir
    /// ContexteEmploiDuTempsClasse, consommé par EmploiDuTempsViewModel.</summary>
    [RelayCommand]
    private void VoirEmploiDuTemps(ClasseCarte carte)
    {
        ContexteEmploiDuTempsClasse.Prochain = (carte.Id, carte.Nom);
        NavigationDemandee?.Invoke(this, "classes-emploi-du-temps");
    }

    /// <summary>"Modifier" (menu "…" de la carte) : ouvre la modale
    /// "Modifier une classe" (Modals/ModifierClasseViewModel), pré-remplie
    /// avec les données réelles de la carte. EnseignantsDisponibles/
    /// MatieresDisponibles réutilisent les listes déjà chargées par
    /// ChargerClassesAsync (aucun nouvel appel réseau). Recharge la liste
    /// entière après une sauvegarde réussie — même patron que
    /// ElevesListeViewModel.ArchiverAsync/ReactiverAsync (jamais de patch en
    /// mémoire d'une carte isolée). Affiche une bannière de succès nommant la
    /// classe (2026-10-04, RAPPORT.md §43) — jusqu'alors la liste se
    /// rechargeait silencieusement, sans aucune confirmation visible.</summary>
    [RelayCommand]
    private async Task ModifierClasseAsync(ClasseCarte carte)
    {
        var affectationsDeLaClasse = _affectationsApi.Where(a => a.ClasseId == carte.Id).ToList();
        var vm = new ModifierClasseViewModel(carte, _enseignantsDisponibles, _matieresDisponibles, affectationsDeLaClasse, _serviceClasses, _serviceAffectations);
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        if (enregistre == true)
        {
            var nom = carte.Nom;
            await ChargerClassesAsync();
            MessageConfirmation = $"{nom} a été modifiée avec succès.";
        }
    }

    /// <summary>"Archiver la classe" (menu "…" de la carte, Point 7.5 de l'audit) : jusqu'ici
    /// inerte — aucune commande Archiver/Réactiver n'existait pour Classe (voir le commentaire
    /// de tête d'ArchiverClasseHandler). Même patron que MatieresListeViewModel.ArchiverAsync.</summary>
    [RelayCommand]
    private async Task ArchiverClasseAsync(ClasseCarte carte)
    {
        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            "Archiver cette classe ?",
            $"{carte.Nom} sera archivée et ne sera plus visible dans la liste des classes actives.",
            ct => _serviceClasses.ArchiverClasseAsync(carte.Id, ct),
            texteConfirmer: "Archiver",
            destructif: true);

        if (confirme)
        {
            var nom = carte.Nom;
            await ChargerClassesAsync();
            MessageConfirmation = $"La classe {nom} a été archivée.";
            ServiceNotifications.Instance.Succes(MessageConfirmation, async () =>
            {
                await _serviceClasses.ReactiverClasseAsync(carte.Id, CancellationToken.None);
                await ChargerClassesAsync();
                MessageConfirmation = $"La classe {nom} est de nouveau active.";
            });
        }
    }

    /// <summary>"Réactiver" (menu "…" de la carte, visible seulement sur une classe archivée) :
    /// même permission que l'archivage (CodesPermission.ClasseArchiver).</summary>
    [RelayCommand]
    private async Task ReactiverClasseAsync(ClasseCarte carte)
    {
        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            "Réactiver cette classe ?",
            $"{carte.Nom} redeviendra visible dans la liste des classes actives.",
            ct => _serviceClasses.ReactiverClasseAsync(carte.Id, ct),
            texteConfirmer: "Réactiver");

        if (confirme)
        {
            var nom = carte.Nom;
            await ChargerClassesAsync();
            MessageConfirmation = $"La classe {nom} est de nouveau active.";
        }
    }

    // ---------- Dupliquer l'année (Point 7.4) ----------

    /// <summary>Libellé du bouton : « Dupliquer 2025-2026 », calculé à partir de l'année en cours
    /// — jamais écrit en dur.</summary>
    [ObservableProperty]
    public partial string TexteBoutonDupliquer { get; set; } = "Préparer l'année suivante";

    /// <summary>Vrai quand une année en cours, une année suivante, le droit de créer une classe
    /// et au moins une classe active à copier sont réunis.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DupliquerAnneeCommand))]
    public partial bool PeutDupliquer { get; set; }

    /// <summary>Pourquoi le bouton est grisé (info-bulle) ; null quand il est disponible.</summary>
    [ObservableProperty]
    public partial string? RaisonDupliquerIndisponible { get; set; }

    private void PreparerDuplication(IReadOnlyList<AnneeScolaireApiDto> annees)
    {
        (_anneeSource, _anneeCible) = AnneesDeDuplication.Determiner(annees, DateTime.UtcNow);
        TexteBoutonDupliquer = _anneeCible is null ? "Préparer l'année suivante" : $"Préparer {_anneeCible.Libelle}";

        var classesActives = _anneeSource is null
            ? 0
            : _classesApi.Count(c => c.AnneeScolaireId == _anneeSource.Id && !c.EstSupprime);

        RaisonDupliquerIndisponible =
            !GardeDroits.Autorise(CodesPermission.ClasseCreer) ? GardeDroits.MessageRefus("créer une classe")
            : _anneeSource is null ? "Aucune année scolaire n'est en cours."
            : _anneeCible is null ? $"Aucune année n'est en préparation après {_anneeSource.Libelle}. Créez d'abord l'année suivante dans Paramètres › Académique."
            : classesActives == 0 ? $"{_anneeSource.Libelle} n'a aucune classe active à dupliquer."
            : null;
        PeutDupliquer = RaisonDupliquerIndisponible is null;
        AideDupliquer = RaisonDupliquerIndisponible
            ?? $"Copie les classes de {_anneeSource!.Libelle} dans {_anneeCible!.Libelle}, avec leurs matières et leurs enseignants. Les élèves, les notes et les paiements ne sont jamais copiés.";
    }

    [ObservableProperty]
    public partial string? AideDupliquer { get; set; }

    /// <summary>« Dupliquer {année} » : copie les classes actives de l'année en cours vers
    /// l'année suivante avec leurs matières et leurs enseignants, après confirmation. Les
    /// élèves ne sont pas copiés ; une classe déjà présente est ignorée. Si aucune classe n'a
    /// pu être copiée, la modale reste ouverte et explique pourquoi (pas de message de succès).</summary>
    [RelayCommand(CanExecute = nameof(PeutDupliquer))]
    private async Task DupliquerAnneeAsync()
    {
        var source = _anneeSource;
        var cible = _anneeCible;
        if (source is null || cible is null) return;

        ResultatDuplicationAnnee? resultat = null;
        // Travail 24e : l'aperçu exact avant d'écrire.
        var apercu = DuplicationStructureAnnee.Apercu(source, cible, _classesApi, _affectationsApi, _enseignantsDisponibles, _matieresDisponibles);
        if (apercu.ClassesCopiees == 0)
        {
            MessageConfirmation = $"Rien à dupliquer : toutes les classes de {source.Libelle} existent déjà en {cible.Libelle}.";
            return;
        }

        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            $"Préparer {cible.Libelle} à partir de {source.Libelle} ?",
            $"Aperçu : {Nombre(apercu.ClassesCopiees, "classe à créer", "classes à créer")}"
            + (apercu.ClassesDejaPresentes > 0 ? $" · {Nombre(apercu.ClassesDejaPresentes, "déjà présente, ignorée", "déjà présentes, ignorées")}" : "")
            + $" · {Nombre(apercu.AffectationsCopiees, "affectation", "affectations")}"
            + (apercu.AffectationsNonReprises > 0 ? $" · {Nombre(apercu.AffectationsNonReprises, "non reprise", "non reprises")} (enseignant inactif ou matière archivée)" : "")
            + $". Les élèves, les notes et les paiements ne sont jamais copiés. Vous pourrez annuler tant que rien n'y est saisi.",
            async ct =>
            {
                resultat = await _duplication.DupliquerAsync(
                    source, cible, _classesApi, _affectationsApi, _enseignantsDisponibles, _matieresDisponibles, ct);
                if (resultat.ClassesCopiees == 0 && resultat.Echecs.Count > 0)
                {
                    throw new DomainException($"Aucune classe n'a pu être dupliquée. {ResumerEchecs(resultat.Echecs)}");
                }
            },
            texteConfirmer: "Préparer");

        if (confirme && resultat is not null)
        {
            _derniereDuplication = (cible, resultat.ClassesCreees ?? []);
            PeutAnnulerDuplication = _derniereDuplication.Value.Classes.Count > 0;
            await ChargerClassesAsync();
            MessageConfirmation = RedigerBilanDuplication(resultat, source, cible);
            // Travail 24e : éviter de préparer la nouvelle année en regardant l'ancienne.
            if (AnneeActive.Selectionnee?.Id != cible.Id && await ServiceModal.Instance.ConfirmerAsync(
                    $"Passer à {cible.Libelle} ?", $"Pour la préparer, la barre latérale affichera {cible.Libelle}. Vous pourrez revenir à tout moment.",
                    _ => Task.CompletedTask, texteConfirmer: $"Passer à {cible.Libelle}"))
            {
                AnneeActive.Choisir(cible.Id);
                await ChargerClassesAsync();
            }
        }
    }

    private (AnneeScolaireApiDto Cible, IReadOnlyList<Guid> Classes)? _derniereDuplication;

    /// <summary>Travail 24e : « Annuler cette duplication » disponible juste après une duplication de ce poste.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AnnulerDuplicationCommand))]
    public partial bool PeutAnnulerDuplication { get; set; }

    /// <summary>Archive exactement les classes créées par la dernière duplication, tant qu'aucun élève n'y est inscrit.</summary>
    [RelayCommand(CanExecute = nameof(PeutAnnulerDuplication))]
    private async Task AnnulerDuplicationAsync()
    {
        if (_derniereDuplication is not { } derniere) return;
        var inscrits = (await _serviceInscriptions.ObtenirInscriptionsAsync(CancellationToken.None))
            .Count(i => derniere.Classes.Contains(i.ClasseId));
        if (inscrits > 0)
        {
            PeutAnnulerDuplication = false;
            MessageConfirmation = $"La duplication ne peut plus être annulée : {Nombre(inscrits, "élève est déjà inscrit", "élèves sont déjà inscrits")} dans ces classes.";
            return;
        }

        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            "Annuler cette duplication ?",
            $"Les {Nombre(derniere.Classes.Count, "classe créée", "classes créées")} en {derniere.Cible.Libelle} seront archivées. Rien d'autre ne change.",
            async ct => { foreach (var id in derniere.Classes) await _serviceClasses.ArchiverClasseAsync(id, ct); },
            texteConfirmer: "Annuler la duplication", destructif: true);
        if (!confirme) return;

        _derniereDuplication = null;
        PeutAnnulerDuplication = false;
        await ChargerClassesAsync();
        MessageConfirmation = $"Duplication annulée : les classes créées en {derniere.Cible.Libelle} sont archivées.";
    }

    private static string RedigerBilanDuplication(ResultatDuplicationAnnee r, AnneeScolaireApiDto source, AnneeScolaireApiDto cible)
    {
        var phrases = new List<string>();
        if (r.ClassesCopiees > 0)
        {
            phrases.Add($"{Nombre(r.ClassesCopiees, "classe a été dupliquée", "classes ont été dupliquées")} de {source.Libelle} vers {cible.Libelle}, " +
                        $"avec {Nombre(r.AffectationsCopiees, "affectation d'enseignant", "affectations d'enseignants")}.");
        }
        else
        {
            phrases.Add($"Aucune classe n'a été copiée vers {cible.Libelle}.");
        }

        if (r.ClassesDejaPresentes > 0)
        {
            phrases.Add($"{Nombre(r.ClassesDejaPresentes, "classe ignorée", "classes ignorées")} : " +
                        $"{(r.ClassesDejaPresentes == 1 ? "elle existe déjà" : "elles existent déjà")} en {cible.Libelle}.");
        }

        if (r.AffectationsNonReprises > 0)
        {
            phrases.Add($"{Nombre(r.AffectationsNonReprises, "affectation non reprise", "affectations non reprises")} (matière archivée ou enseignant inactif).");
        }

        if (r.Echecs.Count > 0)
        {
            phrases.Add($"Non créé : {ResumerEchecs(r.Echecs)}");
        }

        return string.Join(" ", phrases);
    }

    private static string ResumerEchecs(IReadOnlyList<string> echecs)
    {
        const int maximum = 3;
        var visibles = string.Join(" ; ", echecs.Take(maximum));
        return echecs.Count > maximum ? $"{visibles} (et {echecs.Count - maximum} autre(s))" : visibles;
    }

    private static string Nombre(int n, string singulier, string pluriel) => $"{n} {(n == 1 ? singulier : pluriel)}";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(AErreur))]
    public partial string? ErreurChargement { get; set; }

    public bool EstPret => !EstChargement && ErreurChargement is null;
    public bool AErreur => ErreurChargement is not null;

    /// <summary>Bannière de succès (2026-10-04, RAPPORT.md §43) affichée après
    /// un "Enregistrer les modifications" réussi dans la modale "Modifier" —
    /// même mécanisme qu'EnseignantsListeViewModel.MessageConfirmation (§42).
    /// Remise à <c>null</c> au rechargement suivant pour ne pas persister
    /// indéfiniment.</summary>
    [ObservableProperty]
    public partial string? MessageConfirmation { get; set; }

    // Chaque message part aussi en notification flottante (RAPPORT §204) ; les propriétés restent pour les tests.
    partial void OnMessageConfirmationChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Succes(value); }

    [ObservableProperty]
    public partial string TexteEnTete { get; set; } = "Chargement…";

    public ObservableCollection<ClasseCarte> ClassesPrimaire { get; } = [];
    public ObservableCollection<ClasseCarte> ClassesCollege { get; } = [];
    public ObservableCollection<ClasseCarte> ClassesLycee { get; } = [];
    public ObservableCollection<ClasseCarte> ClassesPrescolaire { get; } = [];

    [ObservableProperty]
    public partial bool GroupePrescolaireVisible { get; set; }

    [ObservableProperty]
    public partial bool GroupePrimaireVisible { get; set; }

    [ObservableProperty]
    public partial bool GroupeCollegeVisible { get; set; }

    [ObservableProperty]
    public partial bool GroupeLyceeVisible { get; set; }

    /// <summary>Nombre de cartes actuellement cochées. Recalculé par
    /// <see cref="RecalculerSelection"/> à chaque changement de
    /// <see cref="ClasseCarte.EstSelectionne"/> sur n'importe quelle carte —
    /// même idiome qu'EnseignantsListeViewModel.NombreSelectionnes.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BarreSelectionVisible))]
    [NotifyPropertyChangedFor(nameof(TexteSelection))]
    public partial int NombreSelectionnes { get; set; }

    /// <summary>Visibilité de la barre de sélection groupée : apparaît dès
    /// qu'au moins une carte est cochée.</summary>
    public bool BarreSelectionVisible => NombreSelectionnes > 0;

    public string TexteSelection => $"{NombreSelectionnes} classe(s) sélectionnée(s)";

    /// <summary>ServiceAffectationsEnseignants reste en ligne (HTTP) : pas encore
    /// d'équivalent SQLite local pour ce domaine — écart connu (voir la même
    /// remarque sur FinancesViewModel).</summary>
    public ClassesListeViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IAffectationEnseignantRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IMatiereRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IEnseignantRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>(), ConteneurApplication.Fournisseur.GetService<IEleveRepository>())
    {
    }

    public ClassesListeViewModel(
        IClasseRepository serviceClasses,
        IAffectationEnseignantRepository serviceAffectations,
        IInscriptionRepository serviceInscriptions,
        IMatiereRepository serviceMatieres,
        IEnseignantRepository serviceEnseignants,
        IAnneeScolaireRepository serviceAnneesScolaires,
        IEleveRepository? serviceEleves = null)
    {
        _serviceEleves = serviceEleves;
        _serviceClasses = serviceClasses;
        _serviceAffectations = serviceAffectations;
        _serviceInscriptions = serviceInscriptions;
        _serviceMatieres = serviceMatieres;
        _serviceEnseignants = serviceEnseignants;
        _serviceAnneesScolaires = serviceAnneesScolaires;
        _duplication = new DuplicationStructureAnnee(serviceClasses, serviceAffectations);
        _ = ChargerClassesAsync();
    }

    private async Task ChargerClassesAsync()
    {
        EstChargement = true;
        ErreurChargement = null;
        MessageConfirmation = null;
        CarteConsultee = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Vous devez être connecté pour consulter la liste des classes.";
            EstChargement = false;
            return;
        }

        try
        {
            var ct = CancellationToken.None;
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            var tacheAffectations = _serviceAffectations.ObtenirAffectationsEnseignantsAsync(ct);
            var tacheInscriptions = _serviceInscriptions.ObtenirInscriptionsAsync(ct);
            var tacheMatieres = _serviceMatieres.ObtenirMatieresAsync(ct);
            var tacheEnseignants = _serviceEnseignants.ObtenirEnseignantsAsync(ct);
            var tacheAnnees = _serviceAnneesScolaires.ObtenirAnneesScolairesAsync(ct);
            await Task.WhenAll(tacheClasses, tacheAffectations, tacheInscriptions, tacheMatieres, tacheEnseignants, tacheAnnees);

            _classesApi = tacheClasses.Result; // la duplication a besoin de toutes les années
            // Travail 24c : la liste ne montre que l'année choisie dans la barre latérale (sinon « 3e A » une fois par année).
            var classes = tacheClasses.Result.Where(c => AnneeActive.Selectionnee is not { } annee || c.AnneeScolaireId == annee.Id).ToList();
            _affectationsApi = tacheAffectations.Result;
            PreparerDuplication(tacheAnnees.Result);
            _enseignantsDisponibles = tacheEnseignants.Result;
            _matieresDisponibles = tacheMatieres.Result;
            var nomsEnseignants = tacheEnseignants.Result.ToDictionary(e => e.Id, e => $"{e.Prenom} {e.Nom}");
            var nomsMatieres = tacheMatieres.Result.ToDictionary(m => m.Id, m => m.Nom);
            var titulairesParClasse = tacheAffectations.Result
                .Where(a => a.ProfesseurPrincipal)
                .GroupBy(a => a.ClasseId)
                .ToDictionary(g => g.Key, g => g.First());
            // Même règle que Statistiques et Tableau de bord : élèves actifs seulement, une fois chacun (ReglesEffectif).
            var effectifsParClasse = _serviceEleves is null
                ? tacheInscriptions.Result.GroupBy(i => i.ClasseId).ToDictionary(g => g.Key, g => g.Count())
                : ReglesEffectif.ParClasse(await _serviceEleves.ObtenirElevesAsync(ct), classes, tacheInscriptions.Result);

            _toutesLesClasses.Clear();

            foreach (var classe in classes)
            {
                Guid? titulaireEnseignantId = null;
                string? titulaireNom = null;
                Guid? titulaireMatiereId = null;
                string? titulaireMatiere = null;
                Guid? titulaireAffectationId = null;
                if (titulairesParClasse.TryGetValue(classe.Id, out var affectation))
                {
                    titulaireEnseignantId = affectation.EnseignantId;
                    nomsEnseignants.TryGetValue(affectation.EnseignantId, out titulaireNom);
                    titulaireMatiereId = affectation.MatiereId;
                    nomsMatieres.TryGetValue(affectation.MatiereId, out titulaireMatiere);
                    titulaireAffectationId = affectation.Id;
                }

                var effectif = effectifsParClasse.GetValueOrDefault(classe.Id, 0);

                var carte = new ClasseCarte(classe.Id, classe.Nom, classe.Cycle, classe.TypeEnseignement, classe.Capacite, classe.Salle,
                    classe.NiveauClasseId, classe.AnneeScolaireId, titulaireEnseignantId, titulaireNom, titulaireMatiereId, titulaireMatiere, effectif,
                    classe.EstSupprime, titulaireAffectationId);
                carte.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(ClasseCarte.EstSelectionne)) RecalculerSelection();
                };
                _toutesLesClasses.Add(carte);
            }

            TexteEnTete = classes.Count switch
            {
                0 => "Aucune classe",
                1 => "1 classe",
                _ => $"{classes.Count} classes",
            };
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurChargement = ex.Message;
        }
        catch (Exception ex) // toute panne est dite : jamais « Aucune classe » à la place d'une base illisible
        {
            ErreurChargement = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstChargement = false;
            if (ErreurChargement is not null)
            {
                RaisonDupliquerIndisponible = "Les classes n'ont pas pu être chargées.";
                PeutDupliquer = false;
                AideDupliquer = RaisonDupliquerIndisponible;
            }

            RecalculerSelection();
            AppliquerFiltre();
        }
    }

    private void RecalculerSelection() => NombreSelectionnes = _toutesLesClasses.Count(c => c.EstSelectionne);

    /// <summary>Barre de sélection groupée, "Annuler" : décoche toutes les
    /// cartes — même patron qu'EnseignantsListeViewModel.AnnulerSelection.</summary>
    [RelayCommand]
    private void AnnulerSelection()
    {
        foreach (var carte in _toutesLesClasses) carte.EstSelectionne = false;
    }

    /// <summary>"Exporter" (barre de sélection groupée, 2026-10-04) : construit
    /// un vrai CSV des cartes cochées — même séparation ViewModel/code-behind
    /// qu'ElevesListeViewModel/EnseignantsListeViewModel (le sélecteur de
    /// fichiers du système n'a rien à faire ici). Champs échappés s'ils
    /// contiennent ';'/'"'/un retour à la ligne.</summary>
    public (string NomFichier, byte[] Contenu) ConstruireExportCsv()
    {
        var selection = _toutesLesClasses.Where(c => c.EstSelectionne).ToList();
        var builder = new StringBuilder();
        builder.AppendLine("Nom;Cycle;TypeEnseignement;Capacite;Salle;Titulaire;Effectif");
        foreach (var carte in selection)
        {
            builder.AppendLine(string.Join(';',
                ChamperCsv(carte.Nom),
                carte.CycleLibelle,
                carte.TypeEnseignementLibelle,
                carte.Capacite?.ToString() ?? string.Empty,
                ChamperCsv(carte.Salle ?? string.Empty),
                ChamperCsv(carte.TitulaireNom ?? string.Empty),
                carte.EffectifActuel.ToString()));
        }

        var nomFichier = $"classes-{DateTime.Today:yyyy-MM-dd}.csv";
        return (nomFichier, Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(builder.ToString())).ToArray());
    }

    private static string ChamperCsv(string valeur) => Utilitaires.ChampCsv.Ecrire(valeur);

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    [RelayCommand]
    private void NaviguerVersNouvelleClasse() => NavigationDemandee?.Invoke(this, "classes-nouveau");
}
