using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Services;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Examens;

/// <summary>
/// Alimente ExamensView : les 2 onglets BEPC/Baccalauréat des examens
/// nationaux. Rebranché intégralement le 2026-09-21 (recommandation UX/UI
/// validée) — la première transcription n'avait aucun service Api (4+2
/// candidats figés, stepper toujours dans le même état, tous les boutons
/// inertes ou IsEnabled="False").
///
/// Chaque onglet est un <see cref="SessionExamenPanneauViewModel"/>
/// indépendant qui cherche sa propre session pour l'année scolaire active :
/// "Créer la session" (choix manuel des classes), "Exporter la liste des
/// candidats" (CSV réel + transmission), "Marquer les candidats convoqués",
/// puis Admis(e)/Ajourné(e) par candidat — la session passe automatiquement
/// à "Résultats reçus" côté serveur dès que tous les candidats sont traités.
///
/// Les deux commandes de résultat (MarquerAdmis/MarquerAjourne) vivent ici,
/// au niveau racine, pas sur chaque panneau : CandidatExamenLigne porte
/// désormais son SessionId, ce qui permet à ExamensView de partager un seul
/// DataTemplate de ligne entre les deux onglets (même patron de résolution
/// que NotesView pour ses commandes de tableau, $parent[UserControl]).
/// </summary>
public partial class ExamensViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IAnneeScolaireRepository _serviceAnnees;
    private readonly IClasseRepository _serviceClasses;
    private readonly IEleveRepository _serviceEleves;
    private readonly ISessionExamenRepository _serviceSessions;

    private Dictionary<Guid, EleveApiDto> _elevesParId = [];
    private Dictionary<Guid, ClasseApiDto> _classesParId = [];

    [ObservableProperty]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    public partial string? Erreur { get; set; }

    [ObservableProperty]
    public partial string TexteSessionsActives { get; set; } = "Chargement…";

    public SessionExamenPanneauViewModel PanneauBepc { get; }
    public SessionExamenPanneauViewModel PanneauBac { get; }

    public ExamensViewModel()
        : this(
            ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<ISessionExamenRepository>())
    {
    }

    public ExamensViewModel(
        IAnneeScolaireRepository serviceAnnees, IClasseRepository serviceClasses,
        IEleveRepository serviceEleves, ISessionExamenRepository serviceSessions)
    {
        _serviceAnnees = serviceAnnees;
        _serviceClasses = serviceClasses;
        _serviceEleves = serviceEleves;
        _serviceSessions = serviceSessions;

        PanneauBepc = new SessionExamenPanneauViewModel(TypeExamenApi.Bepc, "BEPC", serviceSessions, () => _elevesParId, () => _classesParId);
        PanneauBac = new SessionExamenPanneauViewModel(TypeExamenApi.Baccalaureat, "Baccalauréat", serviceSessions, () => _elevesParId, () => _classesParId);

        _ = ChargerAsync();
    }

    private async Task ChargerAsync()
    {
        EstChargement = true;
        Erreur = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            Erreur = "Vous devez être connecté pour consulter les examens.";
            EstChargement = false;
            return;
        }

        try
        {
            var ct = CancellationToken.None;
            var tacheAnnees = _serviceAnnees.ObtenirAnneesScolairesAsync(ct);
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            var tacheEleves = _serviceEleves.ObtenirElevesAsync(ct);
            var tacheSessions = _serviceSessions.ObtenirSessionsExamenAsync(ct);
            await Task.WhenAll(tacheAnnees, tacheClasses, tacheEleves, tacheSessions);

            _elevesParId = tacheEleves.Result.ToDictionary(e => e.Id);
            _classesParId = tacheClasses.Result.ToDictionary(c => c.Id);

            var anneeActive = tacheAnnees.Result.OrderByDescending(a => a.DateDebut).FirstOrDefault();
            if (anneeActive is null)
            {
                Erreur = "Aucune année scolaire n'est configurée.";
                return;
            }

            var classesAnnee = tacheClasses.Result.Where(c => c.AnneeScolaireId == anneeActive.Id).ToList();

            await Task.WhenAll(
                PanneauBepc.ChargerAsync(anneeActive.Id, anneeActive.Libelle, classesAnnee, tacheSessions.Result, ct),
                PanneauBac.ChargerAsync(anneeActive.Id, anneeActive.Libelle, classesAnnee, tacheSessions.Result, ct));

            var nbActives = new[] { PanneauBepc.Session, PanneauBac.Session }.Count(s => s is not null);
            TexteSessionsActives = nbActives switch
            {
                0 => "Aucune session",
                1 => "1 session en cours",
                _ => $"{nbActives} sessions en cours",
            };
        }
        catch (AppelApiEchoueException ex)
        {
            Erreur = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            Erreur = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstChargement = false;
        }
    }

    /// <summary>Bouton "Admis(e)" d'une ligne — le panneau propriétaire est
    /// résolu par SessionId (partagé entre les deux onglets, voir le
    /// commentaire de tête).</summary>
    [RelayCommand]
    private Task MarquerAdmisAsync(CandidatExamenLigne ligne) => ResoudrePanneau(ligne).DefinirResultatAsync(ligne, ResultatExamenApi.Admis);

    /// <summary>Bouton "Ajourné(e)" d'une ligne.</summary>
    [RelayCommand]
    private Task MarquerAjourneAsync(CandidatExamenLigne ligne) => ResoudrePanneau(ligne).DefinirResultatAsync(ligne, ResultatExamenApi.Ajourne);

    private SessionExamenPanneauViewModel ResoudrePanneau(CandidatExamenLigne ligne) =>
        PanneauBepc.Session?.Id == ligne.SessionId ? PanneauBepc : PanneauBac;

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    /// <summary>Lien "Voir Statistiques" de chaque onglet — navigation réelle
    /// (même mécanisme que NotesViewModel.VoirBulletinsClasseAsync).</summary>
    [RelayCommand]
    private void VoirStatistiques() => NavigationDemandee?.Invoke(this, "statistiques");
}
