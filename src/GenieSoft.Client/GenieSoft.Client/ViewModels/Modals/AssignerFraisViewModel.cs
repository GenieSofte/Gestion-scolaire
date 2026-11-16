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
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Une période proposée dans la case à cocher "Périodes à assigner" (Point 13.1
/// de l'audit, assignation multi-périodes) — distincte de <see cref="AssignerFraisViewModel.PeriodeSelectionnee"/>,
/// qui reste réservée à la gestion du catalogue (ajout/archivage), jamais à l'assignation
/// elle-même. Chaque période cochée porte sa propre échéance, éditable indépendamment des
/// autres (voir la maquette du Point 13.1).</summary>
public sealed partial class PeriodeChoixLigne : ObservableObject
{
    public PeriodeFraisApiDto Periode { get; }

    [ObservableProperty]
    public partial bool EstCochee { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? Echeance { get; set; }

    public PeriodeChoixLigne(PeriodeFraisApiDto periode) => Periode = periode;
}

/// <summary>
/// Modale "Assigner des frais" (2026-09-20) — crée un échéancier réel
/// (POST /api/echeanciers) pour un élève, avec création à la volée du type
/// de frais et/ou de la période de frais si aucun n'existe encore (une
/// installation neuve n'en a par défaut aucun).
///
/// Audit équipe pluridisciplinaire dédié à cette modale (2026-10-06, RAPPORT.md) :
/// - "Élève" : <see cref="ElevesDisponibles"/> est désormais consommé par un
///   AutoCompleteBox (recherche nom/prénom/matricule, voir AssignerFraisView)
///   plutôt qu'un ComboBox listant tout l'établissement.
/// - "Type de frais"/"Période" : les doublons créés par erreur (aucune
///   vérification d'unicité n'existait nulle part) sont désormais rejetés
///   côté serveur (CreerTypeFraisHandler/CreerPeriodeFraisHandler) — ce
///   ViewModel affiche directement le message renvoyé. Une création par
///   erreur peut désormais être annulée via <see cref="ArchiverTypeAsync"/>/
///   <see cref="ArchiverPeriodeAsync"/> (bouton dédié à côté de chaque
///   sélecteur), ce qui répond à la lacune "aucune suppression possible" —
///   la gestion complète (Modifier, etc.) reste hors périmètre de cette
///   modale, déjà couverte ailleurs pour les grilles tarifaires
///   (ParametresFraisViewModel).
/// - <see cref="TypesDisponibles"/>/<see cref="PeriodesDisponibles"/>
///   n'affichent plus les types/périodes déjà archivés.
/// - Les 3 actions réseau catchent désormais <see cref="DomainException"/> —
///   jusqu'ici manquant, un dépassement de borne Domain (ex. montant total
///   {'>'} 9 999 999 999,99) en mode hors-ligne faisait planter l'application
///   plutôt que d'afficher un message (même défaut que celui déjà corrigé
///   sur Matières début octobre).
///
/// Point 13.1 de l'audit (2026-10-19, assignation multi-périodes) : jusqu'ici,
/// assigner un même type de frais sur 3 périodes exigeait de répéter cette
/// modale 3 fois. <see cref="PeriodesChoix"/> (cases à cocher, une par
/// période du catalogue, chacune avec sa propre échéance éditable) remplace
/// la sélection unique comme source de l'assignation — <see cref="PeriodeSelectionnee"/>/
/// <see cref="PeriodesDisponibles"/> restent, mais réservées à la gestion du
/// catalogue (ajout/archivage d'une période), jamais à l'assignation
/// elle-même. Un seul montant, partagé par toutes les périodes cochées (voir
/// la maquette de l'audit) — <see cref="AssignerAsync"/> appelle
/// <see cref="IEcheancierRepository.CreerEcheanciersAsync"/> (transactionnel,
/// tout ou rien) plutôt que de répéter <see cref="IEcheancierRepository.CreerEcheancierAsync"/>
/// une fois par période.
/// </summary>
public sealed partial class AssignerFraisViewModel : ModalViewModelBase<bool>
{
    private readonly bool _eleveVerrouille;
    private readonly IReadOnlyList<InscriptionApiDto> _inscriptions;
    private readonly ITypeFraisRepository _serviceTypesFrais;
    private readonly IPeriodeFraisRepository _servicePeriodesFrais;
    private readonly IEcheancierRepository _serviceEcheanciers;
    private readonly IGrilleTarifaireRepository _serviceGrillesTarifaires;

    /// <summary>Vrai dès que l'utilisateur modifie <see cref="Montant"/> lui-même —
    /// <see cref="SuggererMontantAsync"/> ne l'écrase alors plus jamais, même si
    /// l'élève/le type/la période changent à nouveau ensuite (même patron que
    /// UtilisateursNouveauViewModel._identifiantModifieManuel).</summary>
    private bool _montantModifieManuel;

    /// <summary>Distingue une écriture programmatique de <see cref="Montant"/> (faite
    /// par <see cref="SuggererMontantAsync"/> elle-même) d'une vraie saisie
    /// utilisateur — sans ce drapeau, OnMontantChanged positionnerait
    /// <see cref="_montantModifieManuel"/> à vrai dès la toute première suggestion
    /// automatique, empêchant toute suggestion future.</summary>
    private bool _enTrainDeSuggererMontant;

    /// <summary>Numéro de la dernière résolution de tarif : une réponse plus ancienne, arrivée en retard, est ignorée.</summary>
    private int _numeroSuggestion;

    public IReadOnlyList<EleveApiDto> ElevesDisponibles { get; }

    [ObservableProperty]
    public partial EleveApiDto? EleveSelectionne { get; set; }

    [ObservableProperty]
    public partial string? ErreurEleve { get; set; }

    /// <summary>Non bloquant (contrairement à <see cref="ErreurEleve"/>) :
    /// signale qu'assigner des frais à cet élève est possible mais inhabituel
    /// — aucune inscription n'existe pour lui, dans aucune classe ni année.
    /// Un échéancier reste légitime sans inscription (acompte de
    /// préinscription, solde d'une année précédente) : on avertit plutôt que
    /// bloquer.</summary>
    [ObservableProperty]
    public partial string? AvertissementEleveNonInscrit { get; set; }

    partial void OnEleveSelectionneChanged(EleveApiDto? value)
    {
        AvertissementEleveNonInscrit = value is not null && !_inscriptions.Any(i => i.EleveId == value.Id)
            ? "Cet élève n'a aucune inscription enregistrée — vérifiez qu'il s'agit bien de l'élève concerné avant de continuer."
            : null;
        _ = SuggererMontantAsync();
    }

    public bool EleveModifiable => !_eleveVerrouille;

    public ObservableCollection<TypeFraisApiDto> TypesDisponibles { get; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ArchiverTypeCommand))]
    public partial TypeFraisApiDto? TypeSelectionne { get; set; }

    [ObservableProperty]
    public partial string? ErreurType { get; set; }

    [ObservableProperty]
    public partial string NouveauTypeNom { get; set; } = string.Empty;

    /// <summary>Le type créé ici se paie une seule fois par an (inscription, tenue) plutôt qu'à chaque période.</summary>
    [ObservableProperty]
    public partial bool NouveauTypeAnnuel { get; set; }

    /// <summary>Un type payé une seule fois par an ne se propose que sur la période annuelle (déjà cochée).</summary>
    public string? AidePeriodes => TypeSelectionne is { Recurrent: false }
        ? "Ce type se paie une seule fois par an : seule la période annuelle est proposée."
        : null;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AssignerCommand))]
    public partial bool EstEnCoursAjoutType { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AssignerCommand))]
    public partial bool EstEnCoursArchiverType { get; set; }

    [ObservableProperty]
    public partial string? MessageConfirmationType { get; set; }

    /// <summary>Confirmation d'archivage INLINE, pas une deuxième modale (2026-10-07, correctif) :
    /// ServiceModal n'autorise qu'une seule modale active à la fois — ouvrir une
    /// ConfirmationViewModel alors que CETTE modale est déjà la modale active levait
    /// systématiquement InvalidOperationException dans l'application réelle, jamais détecté par
    /// les tests existants (qui invoquaient la commande sans d'abord ouvrir ce ViewModel via
    /// ServiceModal.OuvrirAsync, laissant ModalActif à null).</summary>
    [ObservableProperty]
    public partial bool DemandeConfirmationArchiverType { get; set; }

    public ObservableCollection<PeriodeFraisApiDto> PeriodesDisponibles { get; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ArchiverPeriodeCommand))]
    public partial PeriodeFraisApiDto? PeriodeSelectionnee { get; set; }

    [ObservableProperty]
    public partial string? ErreurPeriode { get; set; }

    [ObservableProperty]
    public partial string NouvellePeriodeLibelle { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AssignerCommand))]
    public partial bool EstEnCoursAjoutPeriode { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AssignerCommand))]
    public partial bool EstEnCoursArchiverPeriode { get; set; }

    [ObservableProperty]
    public partial string? MessageConfirmationPeriode { get; set; }

    /// <summary>Même correctif que <see cref="DemandeConfirmationArchiverType"/> ci-dessus.</summary>
    [ObservableProperty]
    public partial bool DemandeConfirmationArchiverPeriode { get; set; }

    /// <summary>Point 13.1 de l'audit — une ligne à cocher par période du catalogue
    /// (<see cref="PeriodesDisponibles"/>), reconstruite après tout ajout/archivage pour
    /// rester synchronisée avec le catalogue. Les cases déjà cochées sont préservées lors
    /// d'une reconstruction (ajout d'une période pendant la saisie, par exemple) ; une
    /// période archivée retire simplement sa ligne.</summary>
    public ObservableCollection<PeriodeChoixLigne> PeriodesChoix { get; } = [];

    private void RegenererPeriodesChoix()
    {
        var dejaCochees = PeriodesChoix.Where(p => p.EstCochee).Select(p => p.Periode.Id).ToHashSet();
        PeriodesChoix.Clear();
        var proposees = TypeSelectionne is null ? PeriodesDisponibles.ToList() : PeriodesDuType.Pour(TypeSelectionne, PeriodesDisponibles);
        foreach (var periode in proposees)
        {
            var ligne = new PeriodeChoixLigne(periode) { EstCochee = dejaCochees.Contains(periode.Id) };
            ligne.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName != nameof(PeriodeChoixLigne.EstCochee)) return;
                if (ligne.EstCochee && ligne.Echeance is null)
                {
                    // Pas raisonnable par défaut (+1 mois par rang de période cochée, voir la
                    // maquette de l'audit) — toujours modifiable ensuite, jamais bloquant.
                    var rang = PeriodesChoix.Count(p => p.EstCochee);
                    ligne.Echeance = DateTimeOffset.Now.AddMonths(rang);
                }
                _ = SuggererMontantAsync();
            };
            PeriodesChoix.Add(ligne);
        }

        if (TypeSelectionne is { Recurrent: false } && PeriodesChoix.Count == 1)
        {
            PeriodesChoix[0].EstCochee = true;
        }
    }

    [ObservableProperty]
    public partial decimal? Montant { get; set; }

    [ObservableProperty]
    public partial string? ErreurMontant { get; set; }

    /// <summary>Vrai tant que <see cref="Montant"/> vient d'une grille tarifaire
    /// résolue automatiquement (RAPPORT.md §74) et n'a pas encore été modifié à la
    /// main — pilote un texte d'aide informatif, jamais un verrouillage du champ :
    /// le montant suggéré reste toujours modifiable (bourse, cas particulier…).</summary>
    [ObservableProperty]
    public partial bool MontantEstSuggere { get; set; }

    /// <summary>Période cochée sans tarif, ou périodes aux tarifs différents : le montant n'est pas pré-rempli, et voici pourquoi. Non bloquant.</summary>
    [ObservableProperty]
    public partial string? AvertissementTarif { get; set; }

    public string? TexteAideMontant => MontantEstSuggere
        ? "Montant suggéré automatiquement par la grille tarifaire — modifiable."
        : null;

    partial void OnMontantEstSuggereChanged(bool value) => OnPropertyChanged(nameof(TexteAideMontant));

    /// <summary>Non bloquant, même esprit que <see cref="AvertissementEleveNonInscrit"/> :
    /// avis de l'utilisateur (2026-10-10) après avoir remarqué qu'on peut assigner — et donc
    /// faire payer — un montant supérieur à celui défini par la grille tarifaire pour cette
    /// combinaison, sans la moindre trace. Une réduction (<see cref="AppliquerReduction"/>)
    /// est déjà tracée et motivée pour DESCENDRE sous le tarif ; rien d'équivalent n'existait
    /// pour le dépasser. Référence recalculée par <see cref="SuggererMontantAsync"/> à chaque
    /// changement d'élève/type/période — <see cref="_montantReferenceGrille"/> reste donc à
    /// jour même après une saisie manuelle (qui arrête, elle, le pré-remplissage automatique).</summary>
    [ObservableProperty]
    public partial string? AvertissementMontantSuperieurGrille { get; set; }

    /// <summary>Dernier montant résolu par la grille tarifaire pour la combinaison élève ×
    /// type × période actuelle — null si aucune grille ne s'applique. Alimente uniquement
    /// <see cref="AvertissementMontantSuperieurGrille"/> ; <see cref="SuggererMontantAsync"/>
    /// s'en sert aussi pour le pré-remplissage automatique tant que le montant n'a pas été
    /// modifié à la main.</summary>
    private decimal? _montantReferenceGrille;

    private void MettreAJourAvertissementDepassementGrille() =>
        AvertissementMontantSuperieurGrille = Montant is { } montant && _montantReferenceGrille is { } reference && montant > reference
            ? $"Ce montant dépasse le tarif défini par la grille tarifaire pour ce type de frais et cette période ({FormaterFcfa(reference)} FCFA) — vérifiez qu'il s'agit bien d'un cas particulier."
            : null;

    partial void OnMontantChanged(decimal? value)
    {
        if (_enTrainDeSuggererMontant) return;
        _montantModifieManuel = true;
        MontantEstSuggere = false;
        MettreAJourAvertissementDepassementGrille();
    }

    partial void OnTypeSelectionneChanged(TypeFraisApiDto? value)
    {
        OnPropertyChanged(nameof(AidePeriodes));
        RegenererPeriodesChoix();
        _ = SuggererMontantAsync();
    }

    /// <summary>Résout le tarif du type sélectionné pour CHAQUE période cochée et la classe actuelle de l'élève (RAPPORT.md §74) — priorité
    /// à la grille du niveau de cette classe, repli sur la grille générique du secteur × type d'enseignement. Un seul montant étant partagé
    /// par les périodes cochées, il n'est pré-rempli que si elles ont toutes le même tarif ; sinon <see cref="AvertissementTarif"/> dit
    /// pourquoi. Signalé le 2026-10-31 : une période sans tarif gardait le montant pré-rempli pour une autre, enregistré sans que personne
    /// ne le voie. N'écrase jamais une saisie manuelle, et ne bloque jamais : la saisie à la main reste possible (cas particulier, acompte).</summary>
    private async Task SuggererMontantAsync()
    {
        var numero = ++_numeroSuggestion;
        var periodes = PeriodesChoix.Where(p => p.EstCochee).Select(p => p.Periode).ToList();
        var inscription = EleveSelectionne is null
            ? null
            : _inscriptions.Where(i => i.EleveId == EleveSelectionne.Id).OrderByDescending(i => i.DateCreation).FirstOrDefault();

        if (TypeSelectionne is null || periodes.Count == 0 || inscription is null)
        {
            AppliquerTarif(null, null);
            return;
        }

        try
        {
            var tarifs = new List<(PeriodeFraisApiDto Periode, decimal? Montant)>();
            foreach (var periode in periodes)
            {
                tarifs.Add((periode, await _serviceGrillesTarifaires.ResoudreMontantSuggereAsync(
                    TypeSelectionne.Id, periode.Id, inscription.ClasseId, CancellationToken.None)));
            }

            // Une demande plus récente est partie pendant l'attente : c'est elle qui décide.
            if (numero != _numeroSuggestion) return;

            var sansTarif = tarifs.Where(t => t.Montant is null).Select(t => $"« {t.Periode.Libelle} »").ToList();
            var montants = tarifs.Where(t => t.Montant is not null).Select(t => t.Montant!.Value).Distinct().ToList();

            if (sansTarif.Count > 0)
            {
                AppliquerTarif(null, $"Aucun tarif n'est défini pour {string.Join(", ", sansTarif)} dans la classe de cet élève. "
                    + "Saisissez le montant, ou ajoutez le tarif dans Paramètres › Frais.");
            }
            else if (montants.Count > 1)
            {
                var detail = string.Join(", ", tarifs.Select(t => $"{t.Periode.Libelle} : {FormaterFcfa(t.Montant!.Value)} FCFA"));
                AppliquerTarif(null, $"Les périodes cochées n'ont pas le même tarif ({detail}). Assignez-les séparément pour respecter chaque tarif.");
            }
            else
            {
                AppliquerTarif(montants[0], null);
            }
        }
        catch (Exception)
        {
            // Purement une commodité : sans tarif lisible, pas de montant pré-rempli, et la saisie manuelle reste possible.
            if (numero == _numeroSuggestion) AppliquerTarif(null, null);
        }
    }

    /// <summary>Pose le tarif résolu : pré-remplit le montant, ou retire celui qu'une suggestion précédente avait mis. Une saisie manuelle
    /// n'est jamais touchée, mais la référence de <see cref="AvertissementMontantSuperieurGrille"/> reste à jour.</summary>
    private void AppliquerTarif(decimal? tarif, string? avertissement)
    {
        _montantReferenceGrille = tarif;
        AvertissementTarif = avertissement;

        if (!_montantModifieManuel && (tarif is not null || MontantEstSuggere))
        {
            _enTrainDeSuggererMontant = true;
            Montant = tarif;
            _enTrainDeSuggererMontant = false;
            MontantEstSuggere = tarif is not null;
        }

        MettreAJourAvertissementDepassementGrille();
    }

    /// <summary>Bascule la réduction (2026-10-07, audit dédié) : répond au besoin de tracer
    /// une bourse/remise accordée à un élève, jusqu'ici impossible autrement qu'en saisissant
    /// directement un <see cref="Montant"/> plus bas, sans aucun motif. Décochée, <see cref="MontantReduction"/>
    /// et <see cref="MotifReduction"/> ne sont ni validés ni envoyés.</summary>
    [ObservableProperty]
    public partial bool AppliquerReduction { get; set; }

    partial void OnAppliquerReductionChanged(bool value)
    {
        if (!value)
        {
            MontantReduction = null;
            MotifReduction = string.Empty;
            ErreurReduction = null;
        }
    }

    [ObservableProperty]
    public partial decimal? MontantReduction { get; set; }

    [ObservableProperty]
    public partial string MotifReduction { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? ErreurReduction { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AssignerCommand))]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public AssignerFraisViewModel(
        EleveApiDto? eleveInitial, IReadOnlyList<EleveApiDto> elevesDisponibles, IReadOnlyList<InscriptionApiDto> inscriptions,
        IReadOnlyList<TypeFraisApiDto> typesFrais, IReadOnlyList<PeriodeFraisApiDto> periodesFrais,
        ITypeFraisRepository serviceTypesFrais, IPeriodeFraisRepository servicePeriodesFrais, IEcheancierRepository serviceEcheanciers,
        IGrilleTarifaireRepository serviceGrillesTarifaires)
    {
        _eleveVerrouille = eleveInitial is not null;
        _inscriptions = inscriptions;
        _serviceTypesFrais = serviceTypesFrais;
        _servicePeriodesFrais = servicePeriodesFrais;
        _serviceEcheanciers = serviceEcheanciers;
        _serviceGrillesTarifaires = serviceGrillesTarifaires;

        ElevesDisponibles = elevesDisponibles;
        EleveSelectionne = eleveInitial;
        TypesDisponibles = new ObservableCollection<TypeFraisApiDto>(typesFrais.Where(t => !t.EstArchive));
        PeriodesDisponibles = new ObservableCollection<PeriodeFraisApiDto>(periodesFrais.Where(p => !p.EstArchive));
        TypeSelectionne = TypesDisponibles.FirstOrDefault();
        PeriodeSelectionnee = PeriodesDisponibles.FirstOrDefault();
        RegenererPeriodesChoix();
    }

    [RelayCommand]
    private async Task AjouterTypeAsync()
    {
        if (string.IsNullOrWhiteSpace(NouveauTypeNom))
        {
            ErreurType = "Entrez un nom avant d'ajouter.";
            return;
        }

        var nom = NouveauTypeNom.Trim();
        if (TypesDisponibles.Any(t => NormaliserPourComparaison(t.Nom) == NormaliserPourComparaison(nom)))
        {
            ErreurType = $"Un type de frais nommé « {nom} » existe déjà — sélectionnez-le dans la liste.";
            return;
        }

        ErreurType = null;
        MessageConfirmationType = null;
        EstEnCoursAjoutType = true;
        try
        {
            var id = await _serviceTypesFrais.CreerTypeFraisAsync(
                new CreerTypeFraisApiRequest(nom, null, Obligatoire: true, Recurrent: !NouveauTypeAnnuel, MontantDefaut: null), CancellationToken.None);

            var nouveau = new TypeFraisApiDto(id, nom, null, true, !NouveauTypeAnnuel, null, Systeme: false, EtablissementId: null);
            TypesDisponibles.Add(nouveau);
            TypeSelectionne = nouveau;
            NouveauTypeNom = string.Empty;
            NouveauTypeAnnuel = false;
            MessageConfirmationType = $"Type de frais « {nom} » ajouté.";
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurType = ex.Message;
        }
        catch (DomainException ex)
        {
            ErreurType = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurType = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursAjoutType = false;
        }
    }

    /// <summary>Annule une création par erreur sans quitter la modale (2026-10-06, audit dédié) —
    /// jusqu'ici, aucun recours n'existait pour retirer un type de frais mal nommé. Confirmation
    /// INLINE (2026-10-07, correctif), jamais une deuxième modale — voir la remarque de tête de
    /// <see cref="DemandeConfirmationArchiverType"/>.</summary>
    private bool PeutArchiverType => TypeSelectionne is not null && !TypeSelectionne.Systeme;

    [RelayCommand(CanExecute = nameof(PeutArchiverType))]
    private void ArchiverType() => DemandeConfirmationArchiverType = true;

    [RelayCommand]
    private void AnnulerArchiverType() => DemandeConfirmationArchiverType = false;

    [RelayCommand(CanExecute = nameof(PeutArchiverType))]
    private async Task ConfirmerArchiverTypeAsync()
    {
        if (TypeSelectionne is not { } type) return;

        DemandeConfirmationArchiverType = false;
        EstEnCoursArchiverType = true;
        try
        {
            await _serviceTypesFrais.ArchiverTypeFraisAsync(type.Id, CancellationToken.None);
            TypesDisponibles.Remove(type);
            TypeSelectionne = TypesDisponibles.FirstOrDefault();
            MessageConfirmationType = $"Type de frais « {type.Nom} » archivé.";
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurType = ex.Message;
        }
        catch (DomainException ex)
        {
            ErreurType = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurType = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursArchiverType = false;
        }
    }

    [RelayCommand]
    private async Task AjouterPeriodeAsync()
    {
        if (string.IsNullOrWhiteSpace(NouvellePeriodeLibelle))
        {
            ErreurPeriode = "Entrez un nom avant d'ajouter.";
            return;
        }

        var libelle = NouvellePeriodeLibelle.Trim();
        if (PeriodesDisponibles.Any(p => NormaliserPourComparaison(p.Libelle) == NormaliserPourComparaison(libelle)))
        {
            ErreurPeriode = $"Une période nommée « {libelle} » existe déjà — sélectionnez-la dans la liste.";
            return;
        }

        ErreurPeriode = null;
        MessageConfirmationPeriode = null;
        EstEnCoursAjoutPeriode = true;
        try
        {
            var code = DeriverCode(libelle);
            var id = await _servicePeriodesFrais.CreerPeriodeFraisAsync(new CreerPeriodeFraisApiRequest(code, libelle), CancellationToken.None);

            var nouvelle = new PeriodeFraisApiDto(id, code, libelle, Systeme: false, EtablissementId: null);
            PeriodesDisponibles.Add(nouvelle);
            PeriodeSelectionnee = nouvelle;
            RegenererPeriodesChoix();
            NouvellePeriodeLibelle = string.Empty;
            MessageConfirmationPeriode = $"Période « {libelle} » ajoutée.";
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurPeriode = ex.Message;
        }
        catch (DomainException ex)
        {
            ErreurPeriode = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurPeriode = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursAjoutPeriode = false;
        }
    }

    private bool PeutArchiverPeriode => PeriodeSelectionnee is not null && !PeriodeSelectionnee.Systeme;

    [RelayCommand(CanExecute = nameof(PeutArchiverPeriode))]
    private void ArchiverPeriode() => DemandeConfirmationArchiverPeriode = true;

    [RelayCommand]
    private void AnnulerArchiverPeriode() => DemandeConfirmationArchiverPeriode = false;

    [RelayCommand(CanExecute = nameof(PeutArchiverPeriode))]
    private async Task ConfirmerArchiverPeriodeAsync()
    {
        if (PeriodeSelectionnee is not { } periode) return;

        DemandeConfirmationArchiverPeriode = false;
        EstEnCoursArchiverPeriode = true;
        try
        {
            await _servicePeriodesFrais.ArchiverPeriodeFraisAsync(periode.Id, CancellationToken.None);
            PeriodesDisponibles.Remove(periode);
            PeriodeSelectionnee = PeriodesDisponibles.FirstOrDefault();
            RegenererPeriodesChoix();
            MessageConfirmationPeriode = $"Période « {periode.Libelle} » archivée.";
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurPeriode = ex.Message;
        }
        catch (DomainException ex)
        {
            ErreurPeriode = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurPeriode = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursArchiverPeriode = false;
        }
    }

    private bool PeutAssigner => !EstEnCours && !EstEnCoursAjoutType && !EstEnCoursAjoutPeriode && !EstEnCoursArchiverType && !EstEnCoursArchiverPeriode;

    [RelayCommand(CanExecute = nameof(PeutAssigner))]
    private async Task AssignerAsync()
    {
        var periodesChoisies = PeriodesChoix.Where(p => p.EstCochee).ToList();

        ErreurEleve = EleveSelectionne is null ? "Sélectionnez un élève." : null;
        ErreurType = TypeSelectionne is null ? "Sélectionnez ou ajoutez un type de frais." : null;
        ErreurPeriode = periodesChoisies.Count == 0 ? "Cochez au moins une période." : null;
        ErreurMontant = Montant is null or <= 0 ? "Le montant doit être strictement positif."
            : Montant > 9_999_999_999.99m ? "Le montant total ne peut pas dépasser 9 999 999 999,99."
            : null;

        ErreurReduction = !AppliquerReduction ? null
            : MontantReduction is null or <= 0 ? "Le montant de la réduction doit être strictement positif."
            : ErreurMontant is null && MontantReduction > Montant ? "La réduction ne peut pas dépasser le montant total."
            : string.IsNullOrWhiteSpace(MotifReduction) ? "Le motif de la réduction est obligatoire."
            : MotifReduction.Trim().Length > 250 ? "Le motif de la réduction ne peut pas dépasser 250 caractères."
            : null;

        if (ErreurEleve is not null || ErreurType is not null || ErreurPeriode is not null || ErreurMontant is not null || ErreurReduction is not null)
            return;

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            // Point 13.1 de l'audit — un seul appel transactionnel (tout ou rien) pour
            // toutes les périodes cochées, plutôt qu'un par période.
            await _serviceEcheanciers.CreerEcheanciersAsync(
                new CreerEcheanciersApiRequest(
                    EleveSelectionne!.Id, TypeSelectionne!.Id, Montant!.Value,
                    periodesChoisies.Select(p => new PeriodeEcheanceApiRequest(p.Periode.Id, p.Echeance?.DateTime)).ToList(),
                    AppliquerReduction ? MontantReduction!.Value : 0m, AppliquerReduction ? MotifReduction.Trim() : null),
                CancellationToken.None);

            Fermer(true);
        }
        catch (AppelApiEchoueException ex)
        {
            MessageErreur = ex.Message;
        }
        catch (DomainException ex)
        {
            MessageErreur = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            MessageErreur = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCours = false;
        }
    }

    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnCours) Fermer(false);
    }

    /// <summary>Compare deux noms/libellés en ignorant la casse et en normalisant les espaces
    /// (ex. "Trimestre  1" / "trimestre 1" sont considérés identiques) — même logique que
    /// CreerTypeFraisHandler/CreerPeriodeFraisHandler côté serveur, appliquée ici pour un retour
    /// immédiat sans aller-retour réseau.</summary>
    private static string NormaliserPourComparaison(string valeur) =>
        string.Join(' ', valeur.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();

    /// <summary>Dérive un code technique à partir d'un libellé saisi
    /// librement (ex. "Trimestre 1" -&gt; "TRIMESTRE_1") : CreerPeriodeFraisApiRequest
    /// exige un code non vide, jamais saisi séparément ici pour garder ce
    /// formulaire d'ajout à un seul champ.</summary>
    private static string DeriverCode(string libelle)
    {
        var builder = new StringBuilder();
        foreach (var caractere in libelle.ToUpperInvariant())
        {
            if (char.IsLetterOrDigit(caractere)) builder.Append(caractere);
            else if (builder.Length > 0 && builder[^1] != '_') builder.Append('_');
        }

        var code = builder.ToString().Trim('_');
        if (code.Length > 30) code = code[..30];
        return code.Length > 0 ? code : $"PERIODE_{Guid.NewGuid():N}"[..15];
    }

    private static string FormaterFcfa(decimal montant) => montant.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ");
}
