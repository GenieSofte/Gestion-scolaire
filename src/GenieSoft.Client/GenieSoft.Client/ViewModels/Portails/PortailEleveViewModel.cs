using System;
using System.Collections.ObjectModel;
using System.Linq;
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
/// Alimente PortailEleveView : aperçu ADMIN réel (pas un self-service élève,
/// hors périmètre — voir docs/superpowers/specs/2026-09-24-portails-eleve-
/// parent-design.md) du portail élève, atteint depuis
/// ElevesFicheViewModel.VoirPortailEleveCommand.
///
/// Câblée le 2026-09-24 (câblage sur données réelles) : identité/classe,
/// relevé de notes et alerte présences viennent désormais de
/// ContextePortailEleve.Prochain et des repositories réels *Local
/// (hors-ligne-first, comme le reste des repositories Élèves/Classes/Notes/
/// Présences déjà livrés) ; à défaut de contexte, repli sur l'élève de
/// démonstration Aminata Souleymane (même élève que ElevesFicheViewModel,
/// voir CalculsPortail.CreerEleveDemonstration). Emploi du temps du jour,
/// stat-grid (Moyenne/Assiduité/Cours aujourd'hui), raccourcis et eyebrow
/// établissement restent des littéraux XAML (décision de portée actée, voir
/// la spec).
/// </summary>
public sealed partial class PortailEleveViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IClasseRepository _serviceClasses;
    private readonly INoteRepository _serviceNotes;
    private readonly IEvaluationRepository _serviceEvaluations;
    private readonly IMatiereRepository _serviceMatieres;
    private readonly IPresenceRepository _servicePresences;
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

    /// <summary>Texte du panneau "Alertes" quand AAlertePresences est vrai
    /// (bonus réel de la spec, remplace le texte figé "Aucune alerte
    /// active.").</summary>
    public string AlertePresencesTexte => AbsencesEnAttenteCount == 1
        ? "1 absence en attente de justification"
        : $"{AbsencesEnAttenteCount} absences en attente de justification";

    public bool AAlertePresences => AbsencesEnAttenteCount > 0;

    partial void OnAbsencesEnAttenteCountChanged(int value)
    {
        OnPropertyChanged(nameof(AlertePresencesTexte));
        OnPropertyChanged(nameof(AAlertePresences));
    }

    public ObservableCollection<NoteLigne> Notes { get; } = [];

    public PortailEleveViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<INoteRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IEvaluationRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IMatiereRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IPresenceRepository>())
    {
    }

    public PortailEleveViewModel(
        IInscriptionRepository serviceInscriptions,
        IClasseRepository serviceClasses,
        INoteRepository serviceNotes,
        IEvaluationRepository serviceEvaluations,
        IMatiereRepository serviceMatieres,
        IPresenceRepository servicePresences)
    {
        _serviceInscriptions = serviceInscriptions;
        _serviceClasses = serviceClasses;
        _serviceNotes = serviceNotes;
        _serviceEvaluations = serviceEvaluations;
        _serviceMatieres = serviceMatieres;
        _servicePresences = servicePresences;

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
            await Task.WhenAll(tacheInscriptions, tacheClasses, tacheNotes, tacheEvaluations, tacheMatieres, tachePresences);

            ClasseAffichee = CalculsPortail.ResoudreClasseAffichee(tacheInscriptions.Result, tacheClasses.Result, _eleve.Id);
            _classeId = tacheInscriptions.Result.LastOrDefault(i => i.EleveId == _eleve.Id)?.ClasseId;
            VoirEmploiDuTempsCommand.NotifyCanExecuteChanged();

            Notes.Clear();
            foreach (var ligne in CalculsPortail.ConstruireNotes(tacheNotes.Result, tacheEvaluations.Result, tacheMatieres.Result, _eleve.Id))
                Notes.Add(ligne);

            AbsencesEnAttenteCount = CalculsPortail.CompterAbsencesEnAttente(tachePresences.Result, _eleve.Id);
        }
        catch (AppelApiEchoueException)
        {
            // Les listes détaillées restent vides plutôt que de bloquer
            // l'affichage du reste du portail — même tolérance qu'ElevesFicheViewModel.
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            // Les listes détaillées restent vides plutôt que de bloquer
            // l'affichage du reste du portail — même tolérance qu'ElevesFicheViewModel.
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
    /// <summary>Classe de l'élève (dernière inscription), connue après le chargement : cible des raccourcis d'emploi du temps.</summary>
    private Guid? _classeId;

    /// <summary>« Emploi du temps complet » et « Semaine complète » : inertes tant que l'écran emploi du temps n'existait pas,
    /// branchés le 2026-10-27 sur l'emploi du temps de la classe.</summary>
    [RelayCommand(CanExecute = nameof(PeutVoirEmploiDuTemps))]
    private void VoirEmploiDuTemps()
    {
        if (_classeId is not { } classeId) return;
        ContexteEmploiDuTempsClasse.Prochain = (classeId, ClasseAffichee);
        NavigationDemandee?.Invoke(this, "classes-emploi-du-temps");
    }

    private bool PeutVoirEmploiDuTemps() => _classeId is not null;

    [RelayCommand]
    private void RetourFiche()
    {
        ContexteFicheEleve.Prochain = _aContexteReel ? _eleve : null;
        NavigationDemandee?.Invoke(this, "eleves-fiche");
    }
}
