using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>
/// Onglet « Compte et sécurité » de Paramètres, refondu le 2026-10-15 (RAPPORT.md §102). L'ancien onglet (trois cartes serrées, un formulaire dont les messages sortaient de l'écran,
/// une liste de postes lue une seule fois, un bouton « Consulter » offert à tous) devient quatre blocs aérés, dans l'ordre où l'on en a besoin :
/// <list type="number">
/// <item><see cref="Compte"/> — qui je suis (lecture seule) et « Se déconnecter » ;</item>
/// <item><see cref="MotDePasse"/> — changer mon mot de passe (critères en direct, confirmation par une modale, bandeau de résultat) ;</item>
/// <item><see cref="Postes"/> — les postes de l'établissement : lequel est celui-ci, autorisé ou non, quand ils se sont synchronisés ;</item>
/// <item><see cref="Journal"/> — un aperçu des dernières entrées du journal d'audit, pour qui y a droit.</item>
/// </list>
/// Cette classe ne garde que l'assemblage : chaque bloc porte son état, ses messages et ses échecs. Les blocs sont RELUS à chaque entrée dans l'onglet
/// (<see cref="ActualiserAsync"/>), et le formulaire de mot de passe est vidé à l'entrée comme à la sortie : un mot de passe ne reste pas en mémoire plus longtemps que nécessaire.
/// </summary>
public sealed partial class ParametresSecuriteViewModel : ViewModelBase
{
    public ParametresSecuriteViewModel(
        IUtilisateurRepository utilisateurs, IAppareilRepository appareils,
        IServiceMonCompte? monCompte = null, IJournalAuditRepository? journalAudit = null, IServiceModal? modal = null,
        IServiceCodesSecours? codesSecours = null)
    {
        Compte = new MonCompteViewModel(monCompte, modal);
        MotDePasse = new ChangementMotDePasseViewModel(utilisateurs, modal);
        CodesSecours = new CodesSecoursViewModel(codesSecours ?? new ServiceCodesSecours());
        Postes = new PostesViewModel(appareils);
        Journal = new ApercuJournalViewModel(journalAudit ?? new ServiceJournalAuditLocal());

        // Les règles du mot de passe refusent l'identifiant : il vient du profil, lu après coup.
        Compte.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MonCompteViewModel.NomUtilisateur))
            {
                MotDePasse.Identifiant = string.IsNullOrEmpty(Compte.NomUtilisateur) ? null : Compte.NomUtilisateur;
                CodesSecours.Identifiant = MotDePasse.Identifiant;
            }

            if (e.PropertyName == nameof(MonCompteViewModel.EtablissementTexte))
            {
                CodesSecours.NomEtablissement = Compte.EtablissementTexte;
            }
        };

        Compte.DeconnexionConfirmee += (_, _) => NavigationDemandee?.Invoke(this, "deconnexion");
        Journal.VoirToutDemande += (_, _) => NavigationDemandee?.Invoke(this, "journal-audit");
    }

    public MonCompteViewModel Compte { get; }

    public ChangementMotDePasseViewModel MotDePasse { get; }

    /// <summary>Codes de secours du compte (mot de passe oublié, lot 2) — administrateurs seulement.</summary>
    public CodesSecoursViewModel CodesSecours { get; }

    public PostesViewModel Postes { get; }

    public ApercuJournalViewModel Journal { get; }

    /// <summary>Demande une navigation (« journal-audit », « deconnexion ») : l'écran Paramètres la relaie à la fenêtre principale, qui sait changer d'écran.</summary>
    public event EventHandler<string>? NavigationDemandee;

    /// <summary>Vrai sur un écran étroit (posé par <see cref="ParametresViewModel"/> d'après la largeur réelle de la fenêtre).</summary>
    [ObservableProperty]
    public partial bool EstCompact { get; set; }

    partial void OnEstCompactChanged(bool value)
    {
        Compte.EstCompact = value;
        MotDePasse.EstCompact = value;
        CodesSecours.EstCompact = value;
        Postes.EstCompact = value;
        Journal.EstCompact = value;
    }

    /// <summary>Non nul si la session connectée n'a pas la permission de consulter cet onglet —
    /// la vue affiche alors ce message à la place des quatre blocs (2026-10-17, sous-projet 1 du
    /// masquage d'écrans sensibles).</summary>
    [ObservableProperty]
    public partial string? AccesRefuseMessage { get; set; }

    /// <summary>Relit les quatre blocs et vide le formulaire de mot de passe. Appelée à l'entrée dans l'onglet ; ne lève jamais (chaque bloc gère son propre échec).</summary>
    public async Task ActualiserAsync()
    {
        if (!GardeDroits.AutoriseUnDe(CodesPermission.JournalAuditConsulter))
        {
            AccesRefuseMessage = GardeDroits.MessageRefus("consulter cet écran");
            return;
        }

        AccesRefuseMessage = null;
        MotDePasse.Reinitialiser();
        await Task.WhenAll(Compte.ChargerAsync(), CodesSecours.ChargerAsync(), Postes.ChargerAsync(), Journal.ChargerAsync());
    }
}
