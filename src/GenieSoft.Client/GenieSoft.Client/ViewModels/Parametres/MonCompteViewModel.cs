using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>Bloc « Mon compte » de l'onglet Compte et sécurité (RAPPORT.md §102, lot 1A) : un onglet « Compte » qui n'affichait rien du compte. Lecture seule — nom, identifiant, rôle,
/// établissement, dernière connexion — et le geste « Se déconnecter », qui partage sa définition avec le pied de la barre latérale (<see cref="ServiceDeconnexion"/>).
/// Jamais le mot de passe, ni son hash.</summary>
public sealed partial class MonCompteViewModel : SectionParametresViewModelBase
{
    private const string EchecChargement = "Votre compte n'a pas pu être lu sur ce poste. Réessayez.";

    private readonly IServiceMonCompte _service;
    private readonly IServiceModal _modal;

    public MonCompteViewModel(IServiceMonCompte? service = null, IServiceModal? modal = null)
    {
        _service = service ?? new ServiceMonCompteLocal();
        _modal = modal ?? ServiceModal.Instance;
    }

    [ObservableProperty]
    public partial string NomComplet { get; set; } = string.Empty;

    /// <summary>L'identifiant de connexion, ou une chaîne vide tant que le profil n'est pas lu (les règles du mot de passe s'en servent).</summary>
    [ObservableProperty]
    public partial string NomUtilisateur { get; set; } = string.Empty;

    /// <summary>L'identifiant tel qu'on l'affiche : « — » tant que le profil n'est pas lu.</summary>
    public string IdentifiantTexte => string.IsNullOrEmpty(NomUtilisateur) ? "—" : NomUtilisateur;

    partial void OnNomUtilisateurChanged(string value) => OnPropertyChanged(nameof(IdentifiantTexte));

    [ObservableProperty]
    public partial string RoleTexte { get; set; } = "—";

    [ObservableProperty]
    public partial string EtablissementTexte { get; set; } = "—";

    [ObservableProperty]
    public partial string DerniereConnexionTexte { get; set; } = "—";

    [ObservableProperty]
    public partial string Initiales { get; set; } = "?";

    /// <summary>Vrai si la session est ouverte mais que le compte n'est pas (encore) dans la base de ce poste.</summary>
    [ObservableProperty]
    public partial bool ProfilIntrouvable { get; set; }

    /// <summary>Levé après une déconnexion confirmée : le conteneur demande alors l'écran de connexion.</summary>
    public event EventHandler? DeconnexionConfirmee;

    public override Task ChargerAsync() => ChargerAvecVerrouAsync(async () =>
    {
        var profil = await _service.ObtenirAsync(CancellationToken.None);
        if (profil is null)
        {
            // La session existe (on est dans Paramètres) mais la copie locale du compte manque : on affiche ce que la session sait, sans inventer le reste.
            ProfilIntrouvable = true;
            NomComplet = SessionUtilisateur.NomComplet ?? "—";
            NomUtilisateur = string.Empty;
            RoleTexte = SessionUtilisateur.RoleAffiche ?? "—";
            EtablissementTexte = "—";
            DerniereConnexionTexte = "—";
            Initiales = CalculerInitiales(NomComplet);
            return;
        }

        ProfilIntrouvable = false;
        NomComplet = profil.NomComplet;
        NomUtilisateur = profil.NomUtilisateur;
        RoleTexte = profil.RoleNom ?? SessionUtilisateur.RoleAffiche ?? "Aucun rôle";
        EtablissementTexte = profil.EtablissementNom ?? "—";
        DerniereConnexionTexte = profil.DerniereConnexion is { } connexion
            ? $"{DatesRelatives.Depuis(connexion, DateTime.UtcNow)} · {DatesRelatives.Absolue(connexion)}"
            : "—";
        Initiales = CalculerInitiales(profil.NomComplet);
    }, EchecChargement);

    [RelayCommand]
    private Task LireConditionsUtilisationAsync() => _modal.OuvrirAsync(DocumentLegalViewModel.ConditionsUtilisation());

    [RelayCommand]
    private Task LirePolitiqueConfidentialiteAsync() => _modal.OuvrirAsync(DocumentLegalViewModel.PolitiqueConfidentialite());

    [RelayCommand]
    private async Task SeDeconnecterAsync()
    {
        try
        {
            if (await ServiceDeconnexion.DemanderAsync(_modal))
            {
                DeconnexionConfirmee?.Invoke(this, EventArgs.Empty);
            }
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, "La déconnexion n'a pas pu être effectuée. Réessayez."));
        }
    }

    internal static string CalculerInitiales(string nomComplet)
    {
        var segments = nomComplet.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return segments.Length switch
        {
            0 => "?",
            1 => segments[0][..1].ToUpperInvariant(),
            _ => (segments[0][..1] + segments[^1][..1]).ToUpperInvariant(),
        };
    }
}
