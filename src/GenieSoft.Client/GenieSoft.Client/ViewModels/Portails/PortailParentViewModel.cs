using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;

using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Portails;

/// <summary>
/// Alimente PortailParentView : aperçu ADMIN réel (pas un self-service
/// parent, hors périmètre — voir docs/superpowers/specs/2026-09-24-portails-
/// eleve-parent-design.md) du portail parent, atteint depuis
/// ElevesFicheViewModel.VoirPortailParentCommand.
///
/// Câblée le 2026-09-24 (câblage sur données réelles) : identité/classe,
/// relevé de notes et alerte présences suivent EXACTEMENT le même câblage
/// que PortailEleveViewModel (via CalculsPortail, factorisé pour éviter la
/// duplication) ; ce portail ajoute les Versements (IEcheancierRepository +
/// IPaiementRepository) et l'identité du premier tuteur lié
/// (IEleveTuteurRepository + ITuteurRepository, tous deux HTTP — aucune
/// version *Local n'existe pour ceux-ci, contrairement à toutes les autres
/// sources de ce ViewModel). À défaut de contexte, repli sur l'élève de
/// démonstration Aminata Souleymane. Emploi du temps, eyebrow établissement
/// et boutons imprimer/télécharger restent des littéraux XAML (décision de
/// portée actée, voir la spec).
/// </summary>
public sealed partial class PortailParentViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IClasseRepository _serviceClasses;
    private readonly INoteRepository _serviceNotes;
    private readonly IEvaluationRepository _serviceEvaluations;
    private readonly IMatiereRepository _serviceMatieres;
    private readonly IPresenceRepository _servicePresences;
    private readonly IEcheancierRepository _serviceEcheanciers;
    private readonly IPaiementRepository _servicePaiements;
    private readonly ITuteurRepository _serviceTuteurs;
    private readonly IEleveTuteurRepository _serviceElevesTuteurs;
    private readonly EleveLigne _eleve;
    private readonly bool _aContexteReel;

    public string NomAffiche => _eleve.Nom;
    public string InitialesAffichees => _eleve.Initiales;

    [ObservableProperty]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    public partial string ClasseAffichee { get; set; } = "—";

    [ObservableProperty]
    public partial int AbsencesEnAttenteCount { get; set; }

    /// <summary>Premier tuteur lié à l'élève ("Tuteur : Prénom Nom"), ou "—"
    /// si aucun résolu — décision de portée actée (V1 : seul le premier
    /// tuteur lié est affiché, voir la spec).</summary>
    [ObservableProperty]
    public partial string TuteurAffiche { get; set; } = "—";

    public string AlertePresencesTexte => AbsencesEnAttenteCount == 1
        ? "1 absence en attente de justification"
        : $"{AbsencesEnAttenteCount} absences en attente de justification";

    public bool AAlertePresences => AbsencesEnAttenteCount > 0;

    /// <summary>Texte de l'EmptyState "Alertes" quand AAlertePresences est
    /// faux — dérivé du prénom réel de l'élève (câblage sur données réelles
    /// 2026-09-24), plutôt que le "Aminata" figé du gabarit d'origine.</summary>
    public string AucuneAlerteTexte => $"Aucune alerte active pour {_eleve.Prenom}.";

    partial void OnAbsencesEnAttenteCountChanged(int value)
    {
        OnPropertyChanged(nameof(AlertePresencesTexte));
        OnPropertyChanged(nameof(AAlertePresences));
    }

    public ObservableCollection<NoteLigne> Notes { get; } = [];
    public ObservableCollection<VersementLigne> Versements { get; } = [];

    public PortailParentViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<INoteRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IEvaluationRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IMatiereRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IPresenceRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IEcheancierRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IPaiementRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<ITuteurRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IEleveTuteurRepository>())
    {
    }

    public PortailParentViewModel(
        IInscriptionRepository serviceInscriptions,
        IClasseRepository serviceClasses,
        INoteRepository serviceNotes,
        IEvaluationRepository serviceEvaluations,
        IMatiereRepository serviceMatieres,
        IPresenceRepository servicePresences,
        IEcheancierRepository serviceEcheanciers,
        IPaiementRepository servicePaiements,
        ITuteurRepository serviceTuteurs,
        IEleveTuteurRepository serviceElevesTuteurs)
    {
        _serviceInscriptions = serviceInscriptions;
        _serviceClasses = serviceClasses;
        _serviceNotes = serviceNotes;
        _serviceEvaluations = serviceEvaluations;
        _serviceMatieres = serviceMatieres;
        _servicePresences = servicePresences;
        _serviceEcheanciers = serviceEcheanciers;
        _servicePaiements = servicePaiements;
        _serviceTuteurs = serviceTuteurs;
        _serviceElevesTuteurs = serviceElevesTuteurs;

        var contexte = ContextePortailEleve.Prochain;
        ContextePortailEleve.Prochain = null;
        _aContexteReel = contexte is not null;
        _eleve = contexte ?? CalculsPortail.CreerEleveDemonstration();

        _ = ChargerAsync();
    }

    private async Task ChargerAsync()
    {
        EstChargement = true;

        if (!_aContexteReel || !SessionUtilisateur.EstConnecte)
        {
            EstChargement = false;
            return;
        }

        try
        {
            var ct = CancellationToken.None;
            var tacheInscriptions = _serviceInscriptions.ObtenirInscriptionsAsync(ct);
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            var tacheNotes = _serviceNotes.ObtenirNotesAsync(ct);
            var tacheEvaluations = _serviceEvaluations.ObtenirEvaluationsAsync(ct);
            var tacheMatieres = _serviceMatieres.ObtenirMatieresAsync(ct);
            var tachePresences = _servicePresences.ObtenirPresencesAsync(ct);
            var tacheEcheanciers = _serviceEcheanciers.ObtenirEcheanciersAsync(ct);
            var tachePaiements = _servicePaiements.ObtenirPaiementsAsync(ct);
            var tacheTuteursLiens = _serviceElevesTuteurs.ObtenirElevesTuteursAsync(ct);
            var tacheTuteurs = _serviceTuteurs.ObtenirTuteursAsync(ct);
            await Task.WhenAll(
                tacheInscriptions, tacheClasses, tacheNotes, tacheEvaluations, tacheMatieres, tachePresences,
                tacheEcheanciers, tachePaiements, tacheTuteursLiens, tacheTuteurs);

            ClasseAffichee = CalculsPortail.ResoudreClasseAffichee(tacheInscriptions.Result, tacheClasses.Result, _eleve.Id);

            Notes.Clear();
            foreach (var ligne in CalculsPortail.ConstruireNotes(tacheNotes.Result, tacheEvaluations.Result, tacheMatieres.Result, _eleve.Id))
                Notes.Add(ligne);

            AbsencesEnAttenteCount = CalculsPortail.CompterAbsencesEnAttente(tachePresences.Result, _eleve.Id);

            Versements.Clear();
            foreach (var ligne in CalculsPortail.ConstruireVersements(tacheEcheanciers.Result, tachePaiements.Result, _eleve.Id))
                Versements.Add(ligne);

            TuteurAffiche = CalculsPortail.ResoudrePremierTuteurAffiche(tacheTuteursLiens.Result, tacheTuteurs.Result, _eleve.Id);
        }
        catch (AppelApiEchoueException)
        {
            // Les listes détaillées restent vides plutôt que de bloquer
            // l'affichage du reste du portail — même tolérance que
            // PortailEleveViewModel/ElevesFicheViewModel.
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            // Les listes détaillées restent vides plutôt que de bloquer
            // l'affichage du reste du portail — même tolérance que
            // PortailEleveViewModel/ElevesFicheViewModel.
        }
        finally
        {
            EstChargement = false;
        }
    }

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    /// <summary>"Retour à la fiche" : transmet l'objet EleveLigne reçu TEL
    /// QUEL (jamais reconstruit — leçon retenue du défaut C2 de la revue
    /// finale du Tableau de bord Enseignant, voir la spec).</summary>
    [RelayCommand]
    private void RetourFiche()
    {
        ContexteFicheEleve.Prochain = _aContexteReel ? _eleve : null;
        NavigationDemandee?.Invoke(this, "eleves-fiche");
    }
}
